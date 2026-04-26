using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CS.Infrastructure.SendGrid.Models;

namespace CS.Services.Email
{
    public class EmailFunction
    {
        private readonly EmailQueueProcessor _processor;
        private readonly ILogger<EmailFunction> _logger;

        public EmailFunction(EmailQueueProcessor processor, ILogger<EmailFunction> logger)
        {
            _processor = processor;
            _logger = logger;
        }

        [FunctionName("ProcessEmailQueueMessage")]
        public async Task RunAsync(
            [ServiceBusTrigger("email-jobs", Connection = "ServiceBusConnection")] EmailMessage message,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Processing email: {To}", message.To);
                await _processor.ProcessAsync(JsonSerializer.Serialize(message));
                _logger.LogInformation("Email processed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process email.");
                throw; // Let Azure retry
            }
        }
    }
}
