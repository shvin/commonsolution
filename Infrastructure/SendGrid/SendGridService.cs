using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Infrastructure.SendGrid.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace CS.Infrastructure.SendGrid
{
    public class SendGridService : ISendGridService
    {
        private readonly ISendGridClient _client; /* registered and injected in Worker.Email */
        private readonly ILogger<SendGridService> _logger;

        public SendGridService(ISendGridClient client, ILogger<SendGridService> logger)
        {
            _client = client;
            _logger = logger;
        }

        public async Task SendAsync(EmailMessage message, string subject, string htmlBody, string? textBody = null)
        {
            var msg = new SendGridMessage
            {
                From = new EmailAddress(message.From, message.FromName),
                Subject = subject,
                HtmlContent = htmlBody,
                PlainTextContent = textBody ?? ""
            };
            msg.AddTo(new EmailAddress(message.To, message.ToName));

            var response = await _client.SendEmailAsync(msg);
            _logger.LogInformation("SendGrid status code: {StatusCode}", response.StatusCode);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Body.ReadAsStringAsync();
                throw new Exception($"SendGrid failed: {error}");
            }
        }
    }
}
