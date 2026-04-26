using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Azure.SignalR.Management;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using System;

namespace SignalRWorker
{
    public class Worker : BackgroundService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<Worker> _logger;
        private ServiceBusProcessor _processor;
        private ServiceBusClient _serviceBusClient;
        private IServiceManager _signalRServiceManager;

        public Worker(IConfiguration config, ILogger<Worker> logger)
        {
            _config = config;
            _logger = logger;

            string sbConnection = _config["Azure:ServiceBusConnection"];
            string queueName = _config["Azure:QueueName"];

            _serviceBusClient = new ServiceBusClient(sbConnection);
            _processor = _serviceBusClient.CreateProcessor(queueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1
            });

            _signalRServiceManager = new ServiceManagerBuilder()
                .WithOptions(o => o.ConnectionString = _config["Azure:SignalRConnectionString"])
                .Build();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _processor.ProcessMessageAsync += OnMessageReceived;
            _processor.ProcessErrorAsync += OnError;

            _logger.LogInformation("Starting message processor...");
            await _processor.StartProcessingAsync(stoppingToken);
        }

        private async Task OnMessageReceived(ProcessMessageEventArgs args)
        {
            IServiceHubContext? hubContext = null;

            try
            {
                var json = args.Message.Body.ToString();
                var userAction = JsonSerializer.Deserialize<UserActionMessage>(json);

                _logger.LogInformation("📥 Received message: Action={Action}, UserId={UserId}, ConnectionId={ConnectionId}",
                    userAction.Action, userAction.UserId, userAction.ConnectionId);


                _logger.LogInformation($"Processing action for {userAction.UserId}");

                hubContext = await _signalRServiceManager.CreateHubContextAsync("SignalRHub");

                for (int i = 0; i <= 100; i += 20)
                {
                    _logger.LogInformation($"📤 Sending progress to user group: {userAction.UserId}");

                    await hubContext.Clients.User(userAction.UserId).SendAsync("ReceiveProgress", $"Progress: {i}%");
                    await Task.Delay(1000);
                }

                /*await hubContext.Clients.Group(userAction.UserId)
                    .SendAsync("ProgressUpdate", "Action completed.", default);*/

                await args.CompleteMessageAsync(args.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message");
            }
            finally
            {
                if (hubContext != null)
                {
                    await hubContext.DisposeAsync();
                }
            }
        }

        private Task OnError(ProcessErrorEventArgs args)
        {
            _logger.LogError(args.Exception, "Service Bus error");
            return Task.CompletedTask;
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
            await _serviceBusClient.DisposeAsync();
            await base.StopAsync(cancellationToken);
        }
    }
}
