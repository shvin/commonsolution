using Azure.Messaging.ServiceBus;
using CS.Base.Interfaces.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.Messaging
{
    public class AzureServiceBusEventBus : IEventBus
    {
        private readonly ServiceBusSender _sender;

        public AzureServiceBusEventBus(ServiceBusClient client, string qName)
        {
            _sender = client.CreateSender(qName);
        }

        public async Task PublishAsync<T>(T @event)
        {
            var json = JsonSerializer.Serialize(@event);

            var message = new ServiceBusMessage(json)
            {
                Subject = typeof(T).Name
            };

            await _sender.SendMessageAsync(message);
        }
    }
}
