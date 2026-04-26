using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Graph;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Register GraphServiceClient as a Singleton
        services.AddSingleton(sp =>
        {
            var tenantId = "e88fe463-a2ef-4d5b-89cd-bbff21700c9f"/*"b2219a39-814d-4c01-85ea-25a4d0f0b7b2"*/; // Environment.GetEnvironmentVariable("AzureAd:TenantId"); //b2219a39-814d-4c01-85ea-25a4d0f0b7b2
            var clientId = "dfc4c970-fbb1-4947-a0f4-87bc1256f326"/*"17281deb-7745-43f9-96d5-6df0f62a50c7"*/; // Environment.GetEnvironmentVariable("AzureAd:ClientId"); //17281deb-7745-43f9-96d5-6df0f62a50c7
            var clientSecret = "pqe8Q~q_wPh2C2KvFu_PeclRkmOx_pA2hj9jfbff"/*"DjQ8Q~Vq6HDGyjv71oDrNnh_T~NFMUG5aNPFQa5a"*/; // Environment.GetEnvironmentVariable("AzureAd:ClientSecret"); // DjQ8Q~Vq6HDGyjv71oDrNnh_T~NFMUG5aNPFQa5a

            // specific "ClientSecretCredential" for App-only auth
            var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            return new GraphServiceClient(credential);
        });
    })
    .Build();

host.Run();
