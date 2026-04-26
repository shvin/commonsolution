using CS.Infrastructure.SendGrid;
using CS.Utilities.EmailTemplates.Interfaces;
using CS.Utilities.EmailTemplates.Services;
using CS.Utilities.EmailTemplates.Storage;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SendGrid;

namespace CS.Services.Email
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = new HostBuilder();
            
            builder.ConfigureAppConfiguration((ctx, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddEnvironmentVariables();
            });
            builder.ConfigureLogging((context, log) =>
            {
                var logconfig = context.Configuration.GetSection("Logging");
                log.AddConfiguration(logconfig);
                log.AddConsole();
            });
            builder.ConfigureWebJobs(b =>
            {
                b.AddExecutionContextBinding();
                b.AddServiceBus();
            });
            builder.ConfigureServices((context, services) =>
            {
                services.AddSingleton<ISendGridService, SendGridService>();
                services.AddSingleton<EmailQueueProcessor>();
                services.AddSingleton<EmailFunction>();
                services.AddSingleton<IEmailRenderer, RazorRenderer>();
                services.AddSingleton<IEmailTemplateStore>(sp => new AzureBlobEmailTemplateStore("DefaultEndpointsProtocol=https;AccountName=stcmintegration001;AccountKey=u2q5z7Q7ipZoUZhpZbxqeHyxU3stp3Jxa30su4/osXOfi6lX4t5sL+izFrvjN/VLDGcpRcnZ3kANKi41Zj6UZQ==;EndpointSuffix=core.windows.net", "email-templates"));
                services.AddSingleton<EmailSender>();

                // SendGrid client (DI)
                services.AddSingleton<ISendGridClient>(sp =>
                    new SendGridClient(context.Configuration["SendGrid:ApiKey"]));
            });

            var host = builder.Build();
            using (host)
            {
                await host.RunAsync();
            }
        }
    }
}