using Microsoft.AspNetCore.SignalR;

namespace CS.WebMVC.Shared.LLMChat.Interface
{
    public interface IChatStrategy
    {
        Task HandleChatAsync(HubCallerContext context, IHubCallerClients clients, string chatId, string question, string responseId, string? entityId, CancellationToken cancellationToken);
    }
}
