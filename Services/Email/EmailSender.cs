using CS.Infrastructure.SendGrid;
using CS.Utilities.EmailTemplates.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CS.Utilities.EmailTemplates.Interfaces;
using CS.Infrastructure.SendGrid.Models;

namespace CS.Services.Email
{
    /* coordinates rendering and sending emails */
    public class EmailSender
    {
        private readonly IEmailRenderer _renderer; /* turns Razor + model into subject + HTML */
        private readonly ISendGridService _delivery; /* dispatches via SendGrid or any other backend */
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(ISendGridService delivery, IEmailRenderer renderer, ILogger<EmailSender> logger)
        {
            _delivery = delivery;
            _renderer = renderer;
            _logger = logger;
        }

        public async Task SendAsync(EmailMessage message)
        {
            var rendered = await _renderer.RenderAsync(/*message.TemplateName*/"AccountRegistration", message.Model, "en");
            await _delivery.SendAsync(message, rendered.Subject, rendered.HtmlBody, rendered.TextBody);
            _logger.LogInformation("Email sent to {Email}", message.To);
        }
    }

}
