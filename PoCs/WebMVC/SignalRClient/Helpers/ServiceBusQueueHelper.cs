using Azure.Messaging.ServiceBus;
using System.Text.Json;
using System.Threading.Tasks;

namespace SignalRClient.Helpers
{
    public static class ServiceBusQueueHelper
    {
        private static string _connectionString;
        private static string _queueName;
        private static ServiceBusClient _client;
        private static ServiceBusSender _sender;

        public static void Initialize(string connectionString, string queueName)
        {
            _connectionString = connectionString;
            _queueName = queueName;
            _client = new ServiceBusClient(_connectionString);
            _sender = _client.CreateSender(_queueName);
        }

        public static async Task EnqueueAsync<T>(T message)
        {
            var json = JsonSerializer.Serialize(message);
            var serviceBusMessage = new ServiceBusMessage(json);
            await _sender.SendMessageAsync(serviceBusMessage);
        }

        public static async Task<ServiceBusReceivedMessage?> ReceiveRawMessageAsync()
        {
            var receiver = _client.CreateReceiver(_queueName);
            var message = await receiver.ReceiveMessageAsync();
            return message;
        }

        public static async Task<T?> DequeueAsync<T>()
        {
            var receiver = _client.CreateReceiver(_queueName);
            var message = await receiver.ReceiveMessageAsync();

            if (message == null)
                return default;

            var body = message.Body.ToString();
            var obj = JsonSerializer.Deserialize<T>(body);

            await receiver.CompleteMessageAsync(message);

            return obj;
        }

        public static async Task CompleteMessageAsync(ServiceBusReceivedMessage message)
        {
            var receiver = _client.CreateReceiver(_queueName);
            await receiver.CompleteMessageAsync(message);
        }
    }
}
