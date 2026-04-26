using Azure.AI.OpenAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Helpers.Rag;
using CS.Infra.Pinecone;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
/*using Newtonsoft.Json.Linq;
*/using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using System.Threading.Tasks;
using ChatMessage = OpenAI.Chat.ChatMessage;
using OpenAIClient = OpenAI.OpenAIClient;
using CS.WebMVC.Shared.LLMChat.Interface;

namespace CS.WebMVC.Shared.LLMChat.Hubs
{
    public class ChatHub : Hub
    {
        private readonly ILogger<ChatHub> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly Func<IServiceProvider, string?, IChatStrategy> _strategySelector;
        private string _pageContext = string.Empty;

        // Stores connection metadata
        private static readonly ConcurrentDictionary<string, (string ChatId, string PageContext, string? CaseId)> _connections = new();

        // NEW: Stores active cancellation tokens. 
        // Key: responseId (Unique per message generation)
        // Value: CancellationTokenSource
        private static readonly ConcurrentDictionary<string, CancellationTokenSource> _activeGenerations = new();

        public ChatHub(ILogger<ChatHub> logger, IServiceScopeFactory scopeFactory, Func<IServiceProvider, string?, IChatStrategy> strategySelector)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
            _strategySelector = strategySelector;
        }

        // 4. SignalR Calls the Hub
        public async Task JoinChat(string chatId, string pageContext, string? caseId = null)
        {
            _pageContext = pageContext;

            _connections[Context.ConnectionId] = (chatId, pageContext, caseId);
            await Groups.AddToGroupAsync(Context.ConnectionId, chatId);

            _logger.LogInformation("Conn {Conn} joined chat {ChatId} | Page={PageContext} | Case={CaseId}",
                Context.ConnectionId, chatId, pageContext, caseId ?? "ALL");
        }

        public async Task StreamAIResponse(string chatId, string question, string responseId)
        {
            if (!_connections.TryGetValue(Context.ConnectionId, out var connInfo))
                return;

            // 1. Create a CancellationTokenSource for this specific request
            using var cts = new CancellationTokenSource();

            // 2. Create a "Linked" Token. 
            // This token cancels if:
            // A) The user clicks "Stop" (triggering cts.Cancel)
            // B) The user disconnects/closes tab (triggering Context.ConnectionAborted)
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, Context.ConnectionAborted);

            // DEBUG LOG 1: Confirm we are trying to add
            _logger.LogInformation("➕ Adding Token for ID: {Id}", responseId);

            // 3. Register the CTS so StopGeneration can find it
            if (!_activeGenerations.TryAdd(responseId, cts))
            {
                _logger.LogWarning("Duplicate responseId received: {ResponseId}", responseId);
                return;
            }

            try
            {
                var (_, _, caseId) = connInfo;

                // Create a DI scope per invocation so Scoped services (PineconeRagService,
                // IAIExecutionContextAccessor, etc.) are resolved correctly instead of
                // being captured from the root container.
                using var scope = _scopeFactory.CreateScope();
                var strategy = _strategySelector(scope.ServiceProvider, caseId);

                // DEBUG LOG 2: Confirm we are entering execution
                _logger.LogInformation("🚀 Starting execution for ID: {Id}. Dict Count: {Count}", responseId, _activeGenerations.Count);

                _logger.LogInformation(
                    "⚙️ Executing {Strategy} for ChatId={ChatId} | CaseId={CaseId}",
                    GetType().Name, chatId, "" ?? "ALL");

                _logger.LogInformation(
                    "🧠 Strategy {Strategy} executing | ChatId={ChatId} | Page={PageContext} | Case={CaseId} | ResponseId={ResponseId}",
                    strategy.GetType().Name, chatId, _pageContext, caseId ?? "ALL", responseId);

                // 4. Pass the LINKED token to the strategy
                await strategy.HandleChatAsync(
                    Context,
                    Clients,
                    chatId,
                    question,
                    responseId,
                    caseId,
                    linkedCts.Token); // <--- Pass token here
            }
            finally
            {
                // 5. Cleanup: Always remove the token from the dictionary when done
                // (whether successful, failed, or cancelled)
                _activeGenerations.TryRemove(responseId, out _);

                // DEBUG LOG 3: Confirm removal
                _logger.LogInformation("➖ Removed Token for ID: {Id}", responseId);
            }
        }

        // NEW: The method called by JavaScript stopGeneration()
        // Change 'void' to 'Task' for better SignalR client handling
        public Task StopGeneration(string responseId)
        {
            // DEBUG LOG 4: Check what we see when stopping
            _logger.LogInformation("🛑 Stop requested for ID: {Id}. Dict Count: {Count}", responseId, _activeGenerations.Count);

            // Check keys to see if there is a mismatch
            if (_activeGenerations.Count > 0 && !_activeGenerations.ContainsKey(responseId))
            {
                _logger.LogWarning("❌ ID Mismatch! Available keys: {Keys}", string.Join(", ", _activeGenerations.Keys));
            }

            if (_activeGenerations.TryGetValue(responseId, out var cts))
            {
                _logger.LogInformation("User requested stop for ResponseId: {ResponseId}", responseId);

                try
                {
                    // Fix: Handle race condition where CTS is disposed 
                    // naturally just as user clicks stop.
                    if (!cts.IsCancellationRequested)
                    {
                        cts.Cancel();
                    }
                }
                catch (ObjectDisposedException)
                {
                    // Swallow this specific exception. 
                    // It means the process finished naturally exactly when the user clicked stop.
                    _logger.LogInformation("Stop requested, but process was already disposed.");
                }
            }

            return Task.CompletedTask;
        }

        public override async Task OnDisconnectedAsync(Exception? ex)
        {
            if (_connections.TryRemove(Context.ConnectionId, out var connInfo))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, connInfo.ChatId);
            }

            // Note: We don't need to manually cancel generations here because 
            // we used CancellationTokenSource.CreateLinkedTokenSource(..., Context.ConnectionAborted)
            // above. SignalR automatically triggers that token when disconnected.

            await base.OnDisconnectedAsync(ex);
        }
    }
}
