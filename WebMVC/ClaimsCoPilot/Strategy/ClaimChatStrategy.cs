using Azure.AI.OpenAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Helpers.Rag;
using CS.Infra.Pinecone;
using CS.WebMVC.Shared.Strategy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Newtonsoft.Json.Linq;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using System.Threading.Tasks;
using ChatMessage = OpenAI.Chat.ChatMessage;
using OpenAIClient = OpenAI.OpenAIClient;

namespace ClaimsCoPilot.Strategy
{
    public class ClaimChatStrategy /*: IChatStrategy*/
    {
        private readonly PineconeRagService _ragService;
        private readonly OpenAIClient _openAiClient;
        private readonly ILogger<ClaimChatStrategy> _logger;

        public ClaimChatStrategy(PineconeRagService ragService, OpenAIClient client, ILogger<ClaimChatStrategy> logger)
        {
            _ragService = ragService;
            _openAiClient = client;
            _logger = logger;
        }

        public async Task HandleChatAsync_BEFORE_ReferenceSection(HubCallerContext context, IHubCallerClients clients, string chatId, string question, string responseId, string? caseId)
        {
            if (caseId is null)
                throw new InvalidOperationException("CaseChatStrategy requires caseId.");

            // 🔎 Query Pinecone
            var retrievedChunks = await _ragService.QueryPagesAsync(question, caseId, topK: 5);

            var contextText = string.Join("\n\n", retrievedChunks.Select((c, i) =>
                $"[{i + 1}] 📄 {c.FileName}, Page {c.PageNumber} (Score: {c.Score:F2})\n{c.Text}"));

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage($"You are a claims assistant for case #{caseId}. Use only the provided context."),
                new UserChatMessage($"Context:\n{contextText}\n\nQuestion:\n{question}")
            };

            var chatClient = _openAiClient.GetChatClient("gpt-4.1");
            var completionUpdates = chatClient.CompleteChatStreamingAsync(messages);

            // Send context preview
            var htmlContext = string.Join("\n", retrievedChunks.Select((chunk, i) => $"""
                <div class="message-content-1">
                    <h4>📄 {chunk.FileName}, Page {chunk.PageNumber} <span class="text-muted">(Score: {chunk.Score:F2})</span></h4>
                    <div class="small" style="white-space: pre-wrap; font-family: monospace;">
                        {System.Net.WebUtility.HtmlEncode(chunk.Text)}
                    </div>
                </div>
            """));
            await clients.Group(chatId).SendAsync("ReceiveContextText", responseId, htmlContext);

            var responseBuilder = new StringBuilder();
            await foreach (var update in completionUpdates)
            {
                if (update.ContentUpdate.Count > 0)
                {
                    var content = update.ContentUpdate[0].Text;
                    responseBuilder.Append(content);
                    await clients.Group(chatId).SendAsync("ReceiveAIResponse", responseId, content);
                }
            }

            var finalResponse = responseBuilder.ToString();

            var enrichedResponse = Regex.Replace(finalResponse, @"\[(\d+)\]", match =>
            {
                int index = int.Parse(match.Groups[1].Value) - 1;

                if (index >= 0 && index < retrievedChunks.Count)
                {
                    var chunk = retrievedChunks[index];
                    var page = chunk.PageNumber;
                    var file = chunk.FileName;

                    return $"<a href=\"#page-{page}\" class=\"context-link bg-warning px-1 rounded text-dark fw-bold\" " +
                           $"data-file=\"{file}\" data-page=\"{page}\">[ {file} (Page {page}) ]</a>";
                }

                return match.Value;
            });

            await clients.Group(chatId).SendAsync("ReceiveAIResponseFinal", responseId, enrichedResponse);
        }

        public async Task HandleChatAsync(
    HubCallerContext context,
    IHubCallerClients clients,
    string chatId,
    string question,
    string responseId,
    string? caseId)
        {
            if (caseId is null)
                throw new InvalidOperationException("CaseChatStrategy requires caseId.");

            // 🔎 Query Pinecone
            var retrievedChunks = await _ragService.QueryPagesAsync(question, caseId, topK: 5);

            var contextText = string.Join("\n\n", retrievedChunks.Select((c, i) =>
                $"[{i + 1}] 📄 {c.FileName}, Page {c.PageNumber} (Score: {c.Score:F2})\n{c.Text}"));

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage($"You are a claims assistant for case #{caseId}. Use only the provided context."),
                new UserChatMessage($"Context:\n{contextText}\n\nQuestion:\n{question}")
            };

            var chatClient = _openAiClient.GetChatClient("gpt-4.1");
            var completionUpdates = chatClient.CompleteChatStreamingAsync(messages);

            // Send context preview (unchanged)
            var htmlContext = string.Join("\n", retrievedChunks.Select((chunk, i) => $"""
                <div class="message-content-1">
                    <h4>📄 {WebUtility.HtmlEncode(chunk.FileName)}, Page {chunk.PageNumber} <span class="text-muted">(Score: {chunk.Score:F2})</span></h4>
                    <div class="small" style="white-space: pre-wrap; font-family: monospace;">
                        {WebUtility.HtmlEncode(chunk.Text)}
                    </div>
                </div>
            """));

            Console.WriteLine($"htmlContext: {htmlContext}");
            await clients.Group(chatId).SendAsync("ReceiveContextText", responseId, htmlContext);

            // Stream response (unchanged)
            var responseBuilder = new StringBuilder();
            await foreach (var update in completionUpdates)
            {
                if (update.ContentUpdate.Count > 0)
                {
                    var content = update.ContentUpdate[0].Text;
                    responseBuilder.Append(content);
                    await clients.Group(chatId).SendAsync("ReceiveAIResponse", responseId, content);
                }
            }

            var finalResponse = responseBuilder.ToString();

            // ✅ NEW: Build a References section instead of inline links
            // 1) Find all [n] occurrences in the final model text.
            var citationMatches = Regex.Matches(finalResponse, @"\[(\d+)\]");
            // 2) Preserve first-seen order & uniqueness.
            var orderedUnique = new List<int>();
            foreach (Match m in citationMatches)
            {
                if (int.TryParse(m.Groups[1].Value, out int oneBased) && !orderedUnique.Contains(oneBased))
                {
                    // ensure it maps to retrievedChunks
                    if (oneBased >= 1 && oneBased <= retrievedChunks.Count)
                        orderedUnique.Add(oneBased);
                }
            }

            string referencesHtml = string.Empty;
            if (orderedUnique.Count > 0)
            {
                // 3) Build the HTML references list.
                var sb = new StringBuilder();
                sb.AppendLine("<hr class=\"my-3\"/>");
                sb.AppendLine("<div class=\"references mt-2\">");
                sb.AppendLine("<h5 class=\"mb-2\">References</h5>");
                sb.AppendLine("<ol class=\"pl-3\">");

                foreach (var oneBased in orderedUnique)
                {
                    var chunk = retrievedChunks[oneBased - 1];
                    var file = WebUtility.HtmlEncode(chunk.FileName ?? "Document");
                    var page = chunk.PageNumber;
                    var excerpt = chunk.Text ?? string.Empty;

                    // Small, safe excerpt
                    var trimmed = excerpt.Length > 220 ? excerpt.Substring(0, 220) + "…" : excerpt;
                    trimmed = WebUtility.HtmlEncode(trimmed);

                    // Link targets your existing page anchors (#page-{page}) and includes data attributes
                    sb.AppendLine($@"
                <li class=""mb-2"">
                    <a href=""#page-{page}"" class=""context-link"" data-file=""{file}"" data-page=""{page}"">
                        [{oneBased}] {file} — Page {page}
                    </a>
                    <div class=""small text-muted mt-1"" style=""white-space:pre-wrap;"">{trimmed}</div>
                </li>");
                }

                sb.AppendLine("</ol>");
                sb.AppendLine("</div>");

                referencesHtml = sb.ToString();
            }
            Console.WriteLine($"referencesHtml: {referencesHtml}");
            // 4) Do NOT alter the inline [n] markers — just append references block.
            var finalWithReferences = finalResponse + referencesHtml;

            await clients.Group(chatId).SendAsync("ReceiveAIResponseFinal", responseId, finalWithReferences);
        }
    }
}
