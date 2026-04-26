using CS.WebMVC.Shared.LLMChat.Interface;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.LLMChat.Strategy
{
    /* ✅ What this gives
     * One entry pipeline
     * Guaranteed status + error consistency
     * No duplicated try/catch
     * No duplicated streaming loops
     * 
     * ✅ What belongs in this base
     * Status emission
     * Error handling
     * Streaming orchestration
     * Confidence emission contract
     * Logging scaffolding
     */

    public abstract class BaseChatStrategy : IChatStrategy
    {
        protected readonly ILogger _logger;

        protected BaseChatStrategy(ILogger logger)
        {
            _logger = logger;
        }

        // ===== ENTRY POINT (Template Method) =====
        public async Task HandleChatAsync(
            HubCallerContext context,
            IHubCallerClients clients,
            string chatId,
            string question,
            string responseId,
            string? businessEntityId,
            CancellationToken cancellationToken) // <--- Token comes in here
        {
            await SendStatus(clients, chatId, responseId,
                stage: "received",
                message: "Analyzing request");

            try
            {
                // 1. Pass token to Delay (allows cancelling during the 2s wait)
                await Task.Delay(2000, cancellationToken);

                // 2. Pass token to the abstract strategy implementation
                await ExecuteAsync(
                    context, clients, chatId, question, responseId, businessEntityId, cancellationToken);

                await SendStatus(clients, chatId, responseId,
                    stage: "completed",
                    message: "Answer ready");
            }
            catch (OperationCanceledException ex) // <--- Catch generic cancellation
            {
                _logger.LogWarning(ex, "{Strategy} cancelled by user", GetType().Name);

                // 🛑 REMOVE THIS BLOCK (or make it Fire-and-Forget)
                /* 
                await SendStatus(clients, chatId, responseId,
                    stage: "stopped",
                    message: "Generation stopped by user.",
                    level: "warning");
                */

                // ✅ FIX: Just return immediately. 
                // This releases the Hub thread instantly so the NEXT message can start.
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Strategy} failed", GetType().Name);

                await SendStatus(clients, chatId, responseId,
                    stage: "failed",
                    message: "Unable to generate a response at this time.",
                    level: "error");
            }
        }

        // ===== TO BE IMPLEMENTED BY STRATEGIES =====

        // 3. Updated Signature to include CancellationToken
        protected abstract Task ExecuteAsync(
            HubCallerContext context,
            IHubCallerClients clients,
            string chatId,
            string question,
            string responseId,
            string? businessEntityId,
            CancellationToken cancellationToken);

        // ===== COMMON HELPERS =====

        protected Task SendStatus(
            IHubCallerClients clients,
            string chatId,
            string responseId,
            string stage,
            string message,
            string level = "info")
        {
            return clients.Group(chatId).SendAsync(
                "ReceiveChatStatus",
                new
                {
                    ResponseId = responseId,
                    Stage = stage,
                    Message = message,
                    Level = level
                });
        }

        protected async Task StreamChatCompletionAsync(
            IHubCallerClients clients,
            string chatId,
            string responseId,
            IAsyncEnumerable<StreamingChatCompletionUpdate> updates,
            StringBuilder responseBuilder,
            CancellationToken ct)
        {
            // When the CancellationToken is cancelled in the Strategy, 
            // this loop will throw OperationCanceledException automatically.
            await foreach (var update in updates.WithCancellation(ct))
            {
                if (update.ContentUpdate.Count == 0)
                    continue;

                var token = update.ContentUpdate[0].Text;

                //_logger.LogDebug("Token: {Token}", token);

                responseBuilder.Append(token);

                await clients.Group(chatId)
                    .SendAsync("ReceiveAIResponse", responseId, token, cancellationToken: ct);
            }
        }

        protected Task SendFinalResponse(
            IHubCallerClients clients,
            string chatId,
            string responseId,
            string finalText)
        {
            return clients.Group(chatId)
                .SendAsync("ReceiveAIResponseFinal", responseId, finalText);
        }

        protected Task SendConfidence(
            IHubCallerClients clients,
            string chatId,
            string responseId,
            int sourcesUsed,
            double avgScore,
            string confidence)
        {
            return clients.Group(chatId).SendAsync(
                "ReceiveChatConfidence",
                new
                {
                    ResponseId = responseId,
                    SourcesUsed = sourcesUsed,
                    AverageScore = avgScore,
                    Confidence = confidence
                });
        }
    }
}
