using Azure.Messaging.ServiceBus;
using CS.Core.Domain.Email;
using CS.Infrastructure.Messaging.AzureServiceBus;
using CS.Infrastructure.SendGrid;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Worker.Email
{
    public class EmailQueueConsumer : ServiceBusQueueConsumerBase<EmailMessage>
    {
        private readonly ISendGridService _emailService;

        public EmailQueueConsumer(ServiceBusClient client, ISendGridService emailService, ILogger<EmailQueueConsumer> logger)
            : base(client, "email-jobs", logger)
        {
            _emailService = emailService;
        }

        protected override Task HandleMessageAsync(EmailMessage message, CancellationToken cancellationToken)
            => _emailService.SendAsync(message, "TBD", "TBD", "TBD");
    }

}
