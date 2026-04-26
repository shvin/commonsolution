using CS.CIG.WebAPI.Twilio;
using Microsoft.Extensions.Logging.AzureAppServices;

namespace CS.WebAPI.Integration
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    // Below provider logs messages in command prompt
                    logging.AddConsole();
                    logging.AddAzureWebAppDiagnostics();
                })
                .ConfigureAppConfiguration((context, config) =>
                {
                    var builtConfig = config.Build();

                    /*var mode = (KeyVaultUsage)Enum.Parse(typeof(KeyVaultUsage), (builtConfig["Secrets:Mode"]));

                    if (mode == KeyVaultUsage.UseClientSecret)
                    {   // => Executed ONLY locally
                        // To do
                    }
                    else
                    {   //UseMsi => Executed ONLY @ Azure
                        *//*var secretClient = new SecretClient(
                                new Uri($"https://{builtConfig["KeyVaultName"]}.vault.azure.net/"),
                                new DefaultAzureCredential());
                        config.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());*//*
                    }*/
                })
                .ConfigureServices((hostingContext, serviceCollection) => serviceCollection
                    .Configure<AzureBlobLoggerOptions>(options =>
                    {
                        options.BlobName = hostingContext.Configuration.GetSection("AzureBlobLogging:BlobName").Value;
                    })
                )
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    // host captures exceptions during startup and attempts to start the server.
                    // if false, errors during startup result in the host exiting
                    webBuilder.CaptureStartupErrors(true);

                    // app captures detailed errors.
                    webBuilder.UseSetting(WebHostDefaults.DetailedErrorsKey, "true");
                    webBuilder.UseStartup<Startup>();
                });
    }
}