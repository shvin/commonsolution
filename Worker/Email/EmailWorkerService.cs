using Azure.Messaging.ServiceBus;
using CS.Worker.Email;
using CS.Worker.Email.Services;

namespace Email
{
    public class EmailWorkerService : BackgroundService
    {
        private readonly ILogger<EmailWorkerService> _logger;
        private readonly ServiceBusProcessor _processor;
        private readonly EmailSender _emailSender;
        //private readonly EmailQueueProcessor _processor;

        public EmailWorkerService(ILogger<EmailWorkerService> logger, EmailQueueProcessor processor)
        {
            _logger = logger;
            //_processor = processor;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            /*while (!stoppingToken.IsCancellationRequested)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                }
                await Task.Delay(1000, stoppingToken);
            }*/
            await _processor.StartProcessingAsync(stoppingToken);
        }
    }
}
