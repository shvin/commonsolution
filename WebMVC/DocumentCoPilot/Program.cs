using CoPilotAdmin.Helpers;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Helpers.Azure;
using CS.Base.Interfaces.Common;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Billing.Services;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Helpers;
using CS.Infrastructure.Common.Services;
using CS.Infrastructure.LLM;
using CS.Services.DocumentAI.Services;
using CS.Services.Workflow;
using CS.Services.Workflow.Implementations;
using CS.WebMVC.Shared.Services.Controllers;
using CS.WebMVC.Shared.Services.DependencyInjection;
using CS.WebMVC.Shared.Services.Hubs;
using CS.WebMVC.Shared.Strategy;
using CS.WebMVC.Shared.UI.Services.DocumentUpload;
using LegalCoPilot.Strategy;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocuPilot
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var env = builder.Environment.EnvironmentName;

            var config = builder.Configuration;

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = "DefaultEndpointsProtocol=https;AccountName=tvnlabs;AccountKey=m4TEMrivy9AbDqj5kRM/PEVnEGCSMxyhQHEalK1ttoV2hRQt4Wfz18xbYQfN+4VfrynCshlyJ4nU+AStB+FcJQ==;EndpointSuffix=core.windows.net",
                        ContainerName = "config",
                        BlobName = $"appsettings.docgpt.shared.json"
                    });

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = "DefaultEndpointsProtocol=https;AccountName=tvnlabs;AccountKey=m4TEMrivy9AbDqj5kRM/PEVnEGCSMxyhQHEalK1ttoV2hRQt4Wfz18xbYQfN+4VfrynCshlyJ4nU+AStB+FcJQ==;EndpointSuffix=core.windows.net",
                        ContainerName = "config",
                        BlobName = $"appsettings.docgpt.{env}.json"
                    });

            config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

            // Add services to the container.
            //builder.Services.AddControllersWithViews();

            builder.Services
                .AddControllersWithViews(o =>
                {
                    o.Filters.Add<AppLayoutFilter>();
                })
                .AddApplicationPart(typeof(CS.WebMVC.Shared.UI.AssemblyMarker).Assembly)
                .AddApplicationPart(typeof(AccountController).Assembly)
                .AddApplicationPart(typeof(PaymentsController).Assembly);
                //.AddNewtonsoftJson();

            /*builder.Services.AddMvcCommonServices(builder.Configuration);
            builder.Services.AddSharedServices(builder.Configuration);*/

            builder.Services.AddWebMvcCommonServices(builder.Configuration);

            builder.Services.AddSignalR(o =>
            {
                o.EnableDetailedErrors = true;
            });

            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 100_000_000; // 100 MB
            });
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                serverOptions.Limits.MaxRequestBodySize = 100_000_000; // 100 MB
            });

            builder.Services.AddScoped<ICommonDocumentUploadService, CommonDocumentUploadService>();

            builder.Services.AddSingleton<IAIExecutionContextAccessor, AIExecutionContextAccessor>();
            builder.Services.AddSingleton<IOpenAICostCalculator, OpenAICostCalculator>();
            builder.Services.AddSingleton<IOpenAIUsageTracker, OpenAIUsageTracker>();
            builder.Services.AddSingleton<IProcessingUsageTracker, ProcessingUsageTracker>();

            builder.Services.AddScoped<ITenantBalanceService, TenantBalanceService>();
            builder.Services.AddScoped<IUsageLogger, UsageLogger>();

            builder.Services.AddScoped<IDocumentChatService, DocumentChatService>();

            builder.Logging.AddConsole();
            builder.Logging.SetMinimumLevel(LogLevel.Debug);

            builder.Services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });

            builder.Services.AddSingleton<DocumentChatStrategy>();

            builder.Services.AddSingleton<Func<string?, IChatStrategy>>(sp => caseId =>
            {
                return sp.GetRequiredService<DocumentChatStrategy>();
            });

            builder.Services.AddScoped<IWorkflowExecutionReader, WorkflowExecutionReader>();
            builder.Services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();

            builder.WebHost.UseStaticWebAssets();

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
