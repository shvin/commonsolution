using Azure.AI.OpenAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Helpers.Rag;
using CS.Infra.Pinecone;
using ClaimsCoPilot.Strategy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Newtonsoft.Json.Linq;
using OpenAI;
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
using CS.WebMVC.Shared.Strategy;

namespace ClaimsCoPilot.Hubs
{
    public class ChatHub : Hub
    {
        private readonly ILogger<ChatHub> _logger;
        private readonly Func<string?, IChatStrategy> _strategyFactory;

        private static readonly ConcurrentDictionary<string, (string ChatId, string PageContext, string? CaseId)> _connections
            = new();

        public ChatHub(ILogger<ChatHub> logger, Func<string?, IChatStrategy> strategyFactory)
        {
            _logger = logger;
            _strategyFactory = strategyFactory;
        }

        public async Task JoinChat(string chatId, string pageContext, string? caseId = null)
        {
            _connections[Context.ConnectionId] = (chatId, pageContext, caseId);
            await Groups.AddToGroupAsync(Context.ConnectionId, chatId);

            _logger.LogInformation("Conn {Conn} joined chat {ChatId} | Page={PageContext} | Case={CaseId}",
                Context.ConnectionId, chatId, pageContext, caseId ?? "ALL");
        }

        public async Task StreamAIResponse(string chatId, string question, string responseId)
        {
            if (!_connections.TryGetValue(Context.ConnectionId, out var connInfo))
                return;

            var (chat, pageContext, caseId) = connInfo;

            var strategy = _strategyFactory(caseId);
            _logger.LogInformation("Resolved chat strategy: {Strategy} (CaseId={CaseId})", strategy.GetType().Name, caseId ?? "GLOBAL");
            //await strategy.HandleChatAsync(Context, Clients, chatId, question, responseId, caseId);
        }
        public override async Task OnConnectedAsync()
        {
            _logger.LogInformation("OnConnected: {Conn}", Context.ConnectionId);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? ex)
        {
            _logger.LogWarning(ex, "Disconnected: {Conn}", Context.ConnectionId);

            if (_connections.TryRemove(Context.ConnectionId, out var connInfo))
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, connInfo.ChatId);

            await base.OnDisconnectedAsync(ex);
        }
    }
}
