using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace CS.Services.SendGrid
{
    public class SendGridEmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ISendGridClient _client;
        private readonly string _fromEmail;
        private readonly string _fromName;
        private readonly Dictionary<string, string> _templates;

        public SendGridEmailService(IConfiguration config)
        {
            _config = config;
            _client = new SendGridClient(_config["SendGrid:ApiKey"]);
            _fromEmail = _config["SendGrid:FromEmail"];
            _fromName = _config["SendGrid:FromName"];
            _templates = _config.GetSection("SendGrid:Templates")
                                .GetChildren()
                                .ToDictionary(x => x.Key, x => x.Value);
            /* Usage 
             * await _emailService.SendTemplateEmailAsync(
                    toEmail: "john@example.com",
                    templateKey: "Welcome",
                    dynamicData: new
                    {
                        user = new { name = "John" },
                        loginUrl = "https://yourapp.com/login"
                    }
                );
             */

        }

        public async Task SendTemplateEmailAsync(string toEmail, string templateKey, object dynamicData, string? toName = null)
        {
            if (!_templates.TryGetValue(templateKey, out var templateId))
                throw new InvalidOperationException($"Template '{templateKey}' not found in config.");

            var msg = new SendGridMessage
            {
                From = new EmailAddress(_fromEmail, _fromName),
                TemplateId = templateId,
                Personalizations = new List<Personalization>
            {
                    new()
                    {
                    Tos = new List<EmailAddress> { new(toEmail, toName) }
                    ,TemplateData = dynamicData
                }
            }
            };

            var response = await _client.SendEmailAsync(msg);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Body.ReadAsStringAsync();
                throw new Exception($"SendGrid failed: {response.StatusCode}\n{body}");
            }
        }
    }
}
