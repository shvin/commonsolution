using Azure.Messaging.ServiceBus;
using CS.Core.Domain.Email;
using CS.Worker.Email.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Worker.Email
{
    public class EmailQueueProcessor
    {
        private readonly ServiceBusProcessor _processor;
        private readonly EmailSender _emailSender;

        public EmailQueueProcessor(ServiceBusClient client, EmailSender sender)
        {
            _emailSender = sender;
            _processor = client.CreateProcessor("email-queue");
            _processor.ProcessMessageAsync += HandleMessageAsync;
            _processor.ProcessErrorAsync += HandleErrorAsync;
        }

        public async Task StartProcessingAsync(CancellationToken token)
        {
            await _processor.StartProcessingAsync(token);
        }

        private async Task HandleMessageAsync(ProcessMessageEventArgs args)
        {
            var json = args.Message.Body.ToString();
            var email = JsonSerializer.Deserialize<EmailMessage>(json);

            if (email != null)
            {
                await _emailSender.SendAsync(email);
                await args.CompleteMessageAsync(args.Message);
            }
        }

        private Task HandleErrorAsync(ProcessErrorEventArgs args)
        {
            // Log error
            return Task.CompletedTask;
        }
    }

}
