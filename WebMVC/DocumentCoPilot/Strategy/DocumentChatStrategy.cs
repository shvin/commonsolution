using Azure.AI.OpenAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.OpenAI;
using CS.Base.Helpers.Rag;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.OpenAI;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.Pinecone;
using CS.WebMVC.Shared.Services.Helpers;
using CS.WebMVC.Shared.Strategy;
using iText.Commons.Actions.Contexts;
using k8s.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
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
using JsonSerializer = System.Text.Json.JsonSerializer;
using OpenAIClient = OpenAI.OpenAIClient;

namespace LegalCoPilot.Strategy
{
    public class DocumentChatStrategy : IChatStrategy
    {
        private readonly PineconeRagService _ragService;
        private readonly OpenAIClient _openAiClient;
        private readonly ILogger<DocumentChatStrategy> _logger;
        private readonly IDocumentChatService _docuChatService;
        private readonly ITenantContext _tenantContext;
        protected readonly IOpenAIUsageTracker _OAIUsageTracker;
        public DocumentChatStrategy(PineconeRagService ragService, IDocumentChatService docuChatService, OpenAIClient client, ILogger<DocumentChatStrategy> logger, ITenantContext tenantContext, IOpenAIUsageTracker OAIUsageTracker)
        {
            _ragService = ragService;
            _openAiClient = client;
            _logger = logger;
            _docuChatService = docuChatService;
            _tenantContext = tenantContext;
            _OAIUsageTracker = OAIUsageTracker;
        }
        public async Task HandleChatAsync(
            HubCallerContext context, IHubCallerClients clients,
            string chatId, string question, string responseId, string? caseId, CancellationToken cancellationToken)
        {
            if (caseId is null)
                throw new InvalidOperationException("CaseChatStrategy requires caseId.");

            var tenantId = _tenantContext.GetTenantId(context.User);
            
            if (tenantId == null)
                throw new InvalidOperationException("TenantId not found in SignalR context.");

            await _docuChatService.UpdateTitleAsync(tenantId, caseId, question);

            _logger.LogInformation($"Querying Document {caseId} in tenant {tenantId}");

            if (question.Trim().Equals("how many pages were indexed?", StringComparison.OrdinalIgnoreCase))
            {
                var pages = await _ragService.GetIndexedPagesAsync(caseId);
                Console.WriteLine($"Pages: {pages.Count}");
                var ordered = pages.OrderBy(x => x).ToList();

                for (int i = 0; i < ordered.Count; i++)
                {
                    Console.Write(ordered[i].ToString().PadLeft(4)); // nice spacing

                    if ((i + 1) % 10 == 0)
                        Console.WriteLine(); // new line every 10 entries
                }

                // final newline if needed
                Console.WriteLine();
                int chunks = await _ragService.GetIndexedChunkCountAsync(caseId);
                Console.WriteLine($"Indexed chunks: {chunks}");
            }

            // 🔎 Query Pinecone
            var retrievedChunks = await _ragService.QueryPagesAsync(question, caseId, topK: 100);

            var contextText = string.Join("\n\n", retrievedChunks.Select((c, i) =>
                $"[{i + 1}] 📄 {c.FileName}, Page {c.PageNumber} (Score: {c.Score:F2})\n{c.Text}"));

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage($"You are a legal assistant for case #{caseId}. Use only the provided context."),
                new UserChatMessage($"Context:\n{contextText}\n\nQuestion:\n{question}")
            };

            var chatClient = _openAiClient.GetChatClient("gpt-5.2");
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

            await clients.Group(chatId).SendAsync("ReceiveContextText", responseId, htmlContext);

            ChatTokenUsage? finalUsage = null;

            // Stream response (unchanged)
            /*var responseBuilder = new StringBuilder();
            await foreach (var update in completionUpdates)
            {
                if (update.ContentUpdate.Count > 0)
                {
                    var content = update.ContentUpdate[0].Text;
                    responseBuilder.Append(content);
                    await clients.Group(chatId).SendAsync("ReceiveAIResponse", responseId, content);
                }
            }*/

            // Stream response + capture token usage
            var responseBuilder = new StringBuilder();

            await foreach (var update in completionUpdates)
            {
                // Stream content as before
                if (update.ContentUpdate.Count > 0)
                {
                    var content = update.ContentUpdate[0].Text;
                    responseBuilder.Append(content);
                    await clients.Group(chatId).SendAsync("ReceiveAIResponse", responseId, content);
                }

                // 🔑 Capture usage ONLY when present (final update)
                if (update.Usage != null)
                {
                    finalUsage = update.Usage;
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

            // 4) Do NOT alter the inline [n] markers — just append references block.
            var finalWithReferences = finalResponse + referencesHtml;

            await clients.Group(chatId).SendAsync("ReceiveAIResponseFinal", responseId, enrichedResponse);

            var responseJson = JsonSerializer.Serialize(new
            {
                type = "chat.completion.content",
                model = "gpt-4.1",
                response = finalResponse,
                generatedAtUtc = DateTimeOffset.UtcNow
            },
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

            if (finalUsage != null)
            {
                _logger.LogInformation(
                    "Chat tokens used | Input: {Input}, Output: {Output}, Total: {Total}",
                    finalUsage.InputTokenCount,
                    finalUsage.OutputTokenCount,
                    finalUsage.TotalTokenCount
                );

                // 🔗 Hook into your existing tracking / quota system
                /*
                await _openAiUsageTracker.TrackAsync(new OpenAIUsageContext
                {
                    TenantId = ...,
                    EntityPublicId = caseId,
                    PromptTokens = finalUsage.InputTokenCount,
                    CompletionTokens = finalUsage.OutputTokenCount,
                    TotalTokens = finalUsage.TotalTokenCount
                });

                await _quotaManager.CheckAndConsumeAsync(
                    new UsageCharge
                    {
                        Provider = "OpenAI",
                        UnitType = UsageUnitType.Tokens,
                        Units = finalUsage.TotalTokenCount,
                        CostUsd = _pricing.Calculate(finalUsage)
                    },
                    _aiContext.Current!
                );
                */
                /*await _OAIUsageTracker.TrackAsync(new OpenAIUsageContext
                {
                    Model = "gpt-4.1",
                    Endpoint = "",
                    RequestBody = JsonConvert.SerializeObject(messages),
                    ResponseBody = JsonConvert.SerializeObject(responseBuilder),

                    TenantId = tenantId,
                    EntityPublicId = caseId,
                    ExecutionId = chatId,
                    CommandName = "CaseChatStrategy",
                    CorrelationId = Guid.NewGuid().ToString()
                });*/
                await _OAIUsageTracker.TrackAsync(new OpenAIStreamingUsageContext
                {
                    TenantId = tenantId,
                    EntityPublicId = caseId!,
                    ExecutionId = responseId,
                    CommandName = nameof(DocumentChatStrategy),
                    CorrelationId = responseId,
                    Model = "gpt-4o",
                    RequestBody = JsonConvert.SerializeObject(new UserChatMessage($"Context:\n{contextText}\n\nQuestion:\n{question}")),
                    ResponseBody = responseJson,

                    PromptTokens = finalUsage.InputTokenCount,
                    CompletionTokens = finalUsage.OutputTokenCount
                });
            }
        }
    }
}
