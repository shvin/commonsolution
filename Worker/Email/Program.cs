using CS.Infrastructure.SendGrid;
using CS.Utilities.EmailTemplates.Interfaces;
using CS.Utilities.EmailTemplates.Services;
using CS.Worker.Email.Services;
using SendGrid;

namespace Email
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);
            var config = builder.Configuration;

            // Register SendGrid client
            builder.Services.AddSingleton<ISendGridClient>(sp =>
            {
                var apiKey = config["SendGrid:ApiKey"];
                return new SendGridClient(apiKey);
            });

            // Register Razor renderer, delivery service, and email sender
            builder.Services.AddSingleton<IEmailRenderer, RazorRenderer>();
            builder.Services.AddSingleton<ISendGridService, SendGridService>();
            builder.Services.AddSingleton<EmailSender>();

            // Add your queue consumer and worker service
            builder.Services.AddSingleton<IEmailQueueConsumer, ServiceBusEmailQueueConsumer>();
            builder.Services.AddHostedService<EmailWorkerService>();

            var host = builder.Build();
            host.Run();
        }
    }
}