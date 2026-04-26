/*using CS.WebMVC.Shared.Services.Strategy;*/
using CS.WebMVC.Shared.LLMChat.Strategy;
using Microsoft.AspNetCore.SignalR;
using OpenAI.Chat;
using System.Text;
using System.Text.Json;
using ChatMessage = OpenAI.Chat.ChatMessage;
using OpenAIClient = OpenAI.OpenAIClient;

namespace LegalCoPilot.Strategy
{
    public class DraftingChatStrategy : BaseChatStrategy
    {
        private readonly OpenAIClient _openAiClient;
        private readonly string _promptPath;
        private readonly string _modelName;
        
        // Cache the prompt in memory so we don't read the disk on every single request
        private static string? _cachedSystemPrompt;

        public DraftingChatStrategy(
            IWebHostEnvironment env,
            IConfiguration config,
            OpenAIClient client,
            ILogger<DraftingChatStrategy> logger)
            : base(logger)
        {
            _openAiClient = client;

            var promptPath = Path.Combine(env.ContentRootPath, "Prompts", "LegalSystemPrompt.txt");

            // 2. Get Model from config (fallback to hardcoded if missing)
            _modelName = config["AI:GlobalChatModel"] ?? "gpt-4.1";
        }

        protected override async Task ExecuteAsync(
            HubCallerContext context,
            IHubCallerClients clients,
            string chatId,
            string question,
            string responseId,
            string? caseId,
            CancellationToken cancellationToken) // <--- CRITICAL FOR STOP BUTTON
        {
            await SendStatus(clients, chatId, responseId, 
                stage: "thinking", 
                message: "Analyzing the selected clause…");

            // Load prompt async
            var systemPrompt = await GetSystemPromptAsync(cancellationToken);

            ChatRequest request;

            request = JsonSerializer.Deserialize<ChatRequest>(question);

            string userMessage = $@"
TASK: Improve the following legal clause.

CLAUSE TEXT:
{request.ClauseText}

USER REQUEST:
{request.Question}";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage($"{question}")
            };

            await SendStatus(clients, chatId, responseId,
                stage: "answering",
                message: "Drafting modified clause…");

            var chatClient = _openAiClient.GetChatClient("gpt-4.1");

            // Pass CancellationToken to the OpenAI SDK
            var updates = chatClient.CompleteChatStreamingAsync(messages, cancellationToken: cancellationToken);

            var responseBuilder = new StringBuilder();
                
            await StreamChatCompletionAsync(
                clients, chatId, responseId, updates, responseBuilder, cancellationToken);

            // Global chat → no document grounding
            await SendConfidence(
                clients, chatId, responseId,
                sourcesUsed: 0,
                avgScore: 0,
                confidence: "Low");

            await SendFinalResponse(
                clients, chatId, responseId,
                responseBuilder.ToString());
        }

        // 3. Helper to get prompt asynchronously (avoids blocking constructor)
        private async ValueTask<string> GetSystemPromptAsync(CancellationToken ct)
        {
            if (!string.IsNullOrEmpty(_cachedSystemPrompt))
                return _cachedSystemPrompt;

            if (File.Exists(_promptPath))
            {
                _cachedSystemPrompt = await File.ReadAllTextAsync(_promptPath, ct);
                return _cachedSystemPrompt;
            }

            string systemPrompt = @"
You are an expert **AI Legal Drafting and Contract Review Assistant**.

Your task is to revise the clause provided by the user.
";

            return systemPrompt /*"You are a helpful legal assistant."*/; // Fallback
        }
    }
    public class ChatRequest
    {
        public string Question { get; set; }
        public string? ClauseText { get; set; }
    }
}
