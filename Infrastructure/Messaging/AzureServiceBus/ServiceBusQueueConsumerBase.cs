using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CS.Infrastructure.Messaging.AzureServiceBus
{
    public abstract class ServiceBusQueueConsumerBase<T> where T : class
    {
        private readonly ServiceBusProcessor _processor;
        private readonly ILogger _logger;

        protected ServiceBusQueueConsumerBase(ServiceBusClient client, string queueName, ILogger logger)
        {
            _logger = logger;
            _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions());
            _processor.ProcessMessageAsync += ProcessMessageHandler;
            _processor.ProcessErrorAsync += ProcessErrorHandler;
        }

        public async Task StartAsync() => await _processor.StartProcessingAsync();
        public async Task StopAsync() => await _processor.StopProcessingAsync();

        private async Task ProcessMessageHandler(ProcessMessageEventArgs args)
        {
            try
            {
                var body = args.Message.Body.ToString();
                var message = JsonSerializer.Deserialize<T>(body);
                if (message != null)
                    await HandleMessageAsync(message, args.CancellationToken);
                await args.CompleteMessageAsync(args.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message.");
                await args.AbandonMessageAsync(args.Message);
            }
        }

        private Task ProcessErrorHandler(ProcessErrorEventArgs args)
        {
            _logger.LogError(args.Exception, "Service Bus Error");
            return Task.CompletedTask;
        }

        protected abstract Task HandleMessageAsync(T message, CancellationToken cancellationToken);
    }
}
