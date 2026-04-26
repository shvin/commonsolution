using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CS.Services.Transcription
{
    public class Program
    {
        // Ref: https://learn.microsoft.com/en-us/azure/app-service/webjobs-sdk-get-started
        static async Task Main()
        {
            var builder = new HostBuilder();
            builder.ConfigureWebJobs(b =>
            {
                //b.AddAzureStorageCoreServices();
                b.AddExecutionContextBinding();
                b.AddTimers();
            });
            builder.ConfigureLogging((context, log) =>
            {
                var logconfig = context.Configuration.GetSection("Logging");
                log.AddConfiguration(logconfig);
                log.AddConsole();
            });
            var host = builder.Build();
            using (host)
            {
                await host.RunAsync();
            }
        }
    }
}
