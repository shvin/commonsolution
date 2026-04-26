using CS.Infra.Pinecone;
using CS.Services.Shared.DependencyInjection;
using CS.WebMVC.Shared.Services.DependencyInjection;
using CS.WebMVC.Shared.Strategy;
using ClaimsCoPilot.Hubs;
using ClaimsCoPilot.Strategy;
using OpenAI;
using System.Net.Http.Headers;
using CS.Services.Analytics.Interfaces;
using CS.Services.Analytics.Services;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureStorage.Services;
using CS.Services.PDF.Services;
using CS.Services.Workflow.Implementations;
using CS.Services.Workflow;
using CS.Services.ClaimsGenie.Interfaces;
using CS.Services.ClaimsGenie.Services;

namespace ClaimsCoPilot
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Access configuration
            var config = builder.Configuration;

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Register shared services from Common
            builder.Services.AddWebMvcCommonServices(builder.Configuration);

            builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = null;
            });

            builder.Services.AddScoped<IClaimService, ClaimService>();

            builder.Services.AddSignalR();

            builder.Services.AddScoped<IKpiService, KpiService>();

            builder.Services.AddSingleton<PineconeRagService>();

            // register OpenAI client with API key from config
            builder.Services.AddSingleton(sp =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                var apiKey = config["OpenAI:ApiKey"];
                return new OpenAIClient(apiKey);
            });

            // register HttpClient with default base address + header
            builder.Services.AddHttpClient("OpenAI", (sp, client) =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                var apiKey = config["OpenAI:ApiKey"];

                client.BaseAddress = new Uri("https://api.openai.com/v1");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            });

            builder.Services.AddSingleton<ClaimChatStrategy>();
            builder.Services.AddSingleton<GlobalChatStrategy>();

            /*builder.Services.AddSingleton<Func<string?, IChatStrategy>>(sp => caseId =>
            {
                if (!string.IsNullOrEmpty(caseId))
                    return sp.GetRequiredService<ClaimChatStrategy>();

                return sp.GetRequiredService<GlobalChatStrategy>();
            });*/

            builder.Services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });

            // ✅ PDF config

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapHub<ChatHub>("/chathub");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
