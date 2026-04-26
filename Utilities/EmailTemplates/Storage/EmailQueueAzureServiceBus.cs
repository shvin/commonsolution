using Azure.Messaging.ServiceBus;
using CS.Utilities.EmailTemplates.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Storage
{
    public class EmailQueueAzureServiceBus : IEmailQueueService
    {
        private readonly ServiceBusSender _sender;

        public EmailQueueAzureServiceBus(string connectionString, string queueName)
        {
            var client = new ServiceBusClient(connectionString);
            _sender = client.CreateSender(queueName);
        }

        public async Task QueueEmailAsync(string templateName, string languageCode, object model, string toEmail)
        {
            var payload = new
            {
                TemplateName = templateName,
                LanguageCode = languageCode,
                Model = model,
                ToEmail = toEmail
            };

            var message = new ServiceBusMessage(System.Text.Json.JsonSerializer.Serialize(payload))
            {
                ContentType = "application/json"
            };

            await _sender.SendMessageAsync(message);
        }
    }
}
