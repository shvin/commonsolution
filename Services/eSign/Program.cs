using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;

namespace CS.Services.eSign
{
    internal class Program
    {
        // Ref: https://learn.microsoft.com/en-us/azure/app-service/webjobs-sdk-get-started
        static async Task Main()
        {
            var builder = new HostBuilder();
            builder.UseEnvironment(EnvironmentName.Development);
            builder.ConfigureWebJobs(b =>
            {
                //b.AddAzureStorageCoreServices();
                //b.AddAzureStorageQueues();
                /*b.AddServiceBus(sbOptions =>
                {
                    sbOptions.AutoCompleteMessages = true;
                    sbOptions.MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(10);
                    sbOptions.MaxConcurrentCalls = 32;
                });
                b.AddCosmosDB();*/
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
                /*var jobHost = host.Services.GetService(typeof(IJobHost)) as JobHost;
                var inputs = new Dictionary<string, object>
                {
                    { "value", "Hello world!" }
                };
                await host.StartAsync();
                await jobHost.CallAsync("ProcessInventoryRecording", inputs);
                await host.StopAsync();*/

                await host.RunAsync();

                /* Ref:
                 * https://medium.com/keka-engineering/azure-timer-jobs-1ab01f88f5df
                 * Below line DID NOT WORK...
                 */
                //await host.StartAsync();
            }
        }
    }
}
