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
    public class EmailQueueProcessor
    {
        private readonly EmailSender _emailSender;
        private readonly ILogger<EmailQueueProcessor> _logger;
        public EmailQueueProcessor(EmailSender emailSender, ILogger<EmailQueueProcessor> logger)
        {
            _emailSender = emailSender;
            _logger = logger;
        }
        public async Task ProcessAsync(string messageJson)
        {
            try
            {
                /*var envelope = JsonSerializer.Deserialize<EmailMessage>(messageJson);*/
                var envelope = JsonSerializer.Deserialize<EmailMessage>(messageJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var keys = envelope?.Model != null 
                    ? envelope.Model.Keys
                    : Enumerable.Empty<string>();

                foreach (var key in keys)
                {
                    Console.WriteLine($"Key: {key}");
                }

                if (envelope == null)
                {
                    _logger.LogWarning("Invalid message format. Could not deserialize EmailEnvelope.");
                    return;
                }

                await _emailSender.SendAsync(envelope);
                _logger.LogInformation("✅ Email sent to {Recipients}", string.Join(", ", envelope.To));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to process and send email.");
                throw;
            }
        }
    }
}