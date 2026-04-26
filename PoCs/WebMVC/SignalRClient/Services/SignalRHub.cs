using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace SignalRClient.Services
{
    public class SignalRHub : Hub
    {
        public async Task SendMessage(string user, string progressPercentage, string connectionId)
        {
            await Clients.Client(connectionId).SendAsync("ReceiveProgress", user, progressPercentage);
        }
    }
}
