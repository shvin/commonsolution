using Azure.Data.Tables;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.OpenAI;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Account;
using CS.Base.Interfaces.Common;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Interfaces.OpenXML;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Base.Settings;
/*using CS.Billing.Services;*/
/*using CS.Common.Options;*/
using CS.Infra.AzureStorage.Services;
using CS.Infra.MicrosoftDocument.Services;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenXML;
using CS.Infrastructure.Common.Services;
using CS.Infrastructure.LLM;
/*using CS.Services.DocumentAI.Services;*/
using CS.Services.LegalGenie.Services;
using CS.Services.LegalGenie.Utilities;
using CS.Services.PDF.Services;
/*using CS.Services.Shared.Workflows;
*/using CS.Services.Workflow;
using CS.Services.Workflow.Implementations;
/*using CS.WebMVC.Shared.Services.Controllers;
using CS.WebMVC.Shared.Services.DependencyInjection;
using CS.WebMVC.Shared.Services.Helpers;
using CS.WebMVC.Shared.Services.Hubs;
using CS.WebMVC.Shared.Strategy;
using CS.WebMVC.Shared.UI.Services.DocumentUpload;*/
using DiffPlex;
/*using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
*/using LegalCoPilot.Helpers;
using LegalCoPilot.Strategy;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyLexPilot.Services;
using System.Text.Json;
using System.Text.Json.Serialization;
using CaseChatStrategy = LegalCoPilot.Strategy.CaseChatStrategy;
using GlobalChatStrategy = LegalCoPilot.Strategy.GlobalChatStrategy;

using WebShell.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Controllers;
using CS.WebMVC.Shared.WebFoundation.Extensions;
using CS.WebMVC.Shared.WebSecurity.Extensions;
using CS.WebMVC.Shared.RAGCore.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Services;
using CS.WebMVC.Shared.DocumentUpload;
using CS.WebMVC.Shared.LLMChat;
using CS.Billing.Services;
using CS.WebMVC.Shared.LLMChat.Hubs;
using CS.Infrastructure.AzureTableStorage.Extensions;
using CS.Services.SaaS.Extensions;
using CS.Services.Billing.Extensions;
using CS.Services.Payments.Extensions;
using Azure.Messaging.ServiceBus;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using CS.Base.Helpers.Streams.Interfaces;
using CS.Base.Helpers.Streams.Services;
using CS.WebMVC.Shared.LLMChat.Interface;
using System.Net.Http.Headers;
using OpenAI;

namespace LegalCoPilot
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var env = builder.Environment.EnvironmentName;

            // Access configuration
            var config = builder.Configuration;
            /*builder.Configuration
                .AddJsonFile("appsettings.shared.json", optional: false)
                .AddJsonFile($"appsettings.{env}.json", optional: true);*/

            string storageConnectionString = "DefaultEndpointsProtocol=https;AccountName=mylexpilotindiaprd;AccountKey=yloU0Ic5zhj4IlmwmR/lcky/mL9/FaMX92Lz3VnJG3bCCpwgeeTfp6WXmyVB126t6MJ5R9i1sHFI+AStq+aIFA==;EndpointSuffix=core.windows.net";
            string blobContainerName = "config";
            string appName = "mylexpilot";

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = storageConnectionString,
                        ContainerName = blobContainerName,
                        BlobName = $"{appName}.appsettings.mvc.shared.json"
                    });

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = storageConnectionString,
                        ContainerName = blobContainerName,
                        BlobName = $"{appName}.appsettings.mvc.{env}.json"
                    });

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = storageConnectionString,
                        ContainerName = blobContainerName,
                        BlobName = $"{appName}.appsettings.worker.shared.cloudservices.json"
                    });

            /*// 🔧 Add services
            builder.Services
                .AddControllersWithViews()
                .AddApplicationPart(typeof(AccountController).Assembly)
                .AddApplicationPart(typeof(PaymentsController).Assembly)
                .AddNewtonsoftJson(options =>
                {
                    // Use the default C# naming (PascalCase)
                    options.SerializerSettings.ContractResolver =
                        new Newtonsoft.Json.Serialization.DefaultContractResolver();
                });*/
            // ABOVE code replaced by BELOW code
            builder.Services
                .AddControllersWithViews()
                .AddApplicationPart(typeof(AccountController).Assembly)
                .AddNewtonsoftJson(options =>
                {
                    // Use the default C# naming (PascalCase)
                    options.SerializerSettings.ContractResolver =
                        new Newtonsoft.Json.Serialization.DefaultContractResolver();
                });

            /*builder.Services.AddWebMvcCommonServices(builder.Configuration);*/
            /* COPY from above and 'hard-code here, for now' */

            builder.Services.AddControllersWithViews();

            builder.Services.AddWebShell(options =>
            {
                options.AppName = "MyLexPilot";
                options.PortalName = "Legal Assistant";
                options.ThemeColor = "#1e40af"; // your blue theme
            });

            builder.Services
                .AddWebFoundation()
                .AddWebSecurity(builder.Configuration)
                .AddAzureADExtADAuthentication(builder.Configuration)
                .AddAzureTableStorage(builder.Configuration)
                .AddSaaSCore()
                .AddRAGServices()
                .AddBilling()
                .AddPayments(builder.Configuration);

            builder.Services.AddSignalR();

            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 100_000_000; // 100 MB
            });
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                serverOptions.Limits.MaxRequestBodySize = 100_000_000; // 100 MB
            });

            builder.Services.AddScoped<ICommonDocumentUploadService, CommonDocumentUploadService>();

            builder.Logging.AddConsole();
            builder.Logging.SetMinimumLevel(LogLevel.Debug);

            //builder.Services.AddTransient<IWorkflowBuilder, JsonWorkflowBuilder>();

            builder.Services.AddScoped<CasePromotionService>();

            builder.Services.AddScoped<ILegalCaseService, LegalCaseService>();

            builder.Services.AddScoped<CaseChatStrategy>();
            builder.Services.AddScoped<GlobalChatStrategy>();
            builder.Services.AddScoped<DraftingChatStrategy>();

            // Strategy selector: Singleton lambda that receives a scoped IServiceProvider at call time.
            // The hub creates a DI scope per StreamAIResponse invocation and passes scope.ServiceProvider here,
            // so all Scoped dependencies (PineconeRagService, etc.) are resolved correctly.
            builder.Services.AddSingleton<Func<IServiceProvider, string?, IChatStrategy>>(_ => (sp, caseId) =>
            {
                if (string.Equals(caseId, "draftingassistant", StringComparison.OrdinalIgnoreCase))
                    return sp.GetRequiredService<DraftingChatStrategy>();

                if (string.Equals(caseId, "legalassistant", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrEmpty(caseId))
                    return sp.GetRequiredService<GlobalChatStrategy>();

                return sp.GetRequiredService<CaseChatStrategy>();
            });

            builder.Services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });

            // ✅ PDF Services
            builder.Services.AddScoped<IPdfService, PdfService>();

            builder.Services.AddScoped<IWorkflowExecutionReader, WorkflowExecutionReader>();
            builder.Services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();

            builder.Services.AddSingleton(provider =>
            {
                var json = File.ReadAllText("WorkflowPolicies/workflow-outcome-policies.json");
                return JsonSerializer.Deserialize<WorkflowOutcomePolicyConfig>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        Converters =
                        {
                            new JsonStringEnumConverter()
                        }
                    })!;
            });

            builder.Services.AddOptions<Dictionary<string, OpenAIModelPricing>>()
                .Bind(config.GetSection("OpenAI:Pricing"))
                .Validate(d => d.Count > 0, "OpenAI pricing configuration is missing or empty").ValidateOnStart();

            builder.Services.AddSingleton<IWorkflowNextStepService, JsonWorkflowNextStepService>();

            builder.Services.AddScoped<IAIExecutionContextAccessor, AIExecutionContextAccessor>();
            builder.Services.AddSingleton<IOpenAICostCalculator, OpenAICostCalculator>();
            builder.Services.AddSingleton<IOpenAIUsageTracker, OpenAIUsageTracker>();
            builder.Services.AddSingleton<IProcessingUsageTracker, ProcessingUsageTracker>();

            builder.Services.AddScoped<ITenantBalanceService, TenantBalanceService>();
            builder.Services.AddScoped<IUsageLogger, UsageLogger>();

            // REMOVED assuming not required
            /*builder.Services.AddScoped<IUserOnboardingState, UserOnboardingState>();*/
            
            //builder.Services.AddScoped<IDocumentChatService, DocumentChatService>();

            builder.Services.Configure<OpenAISettings>(config.GetSection("OpenAI"));
            builder.Services.AddScoped<IOpenAILegalCaseClient, OpenAILegalCaseClient>();

            builder.Services.AddScoped<IDocumentService, DocumentService>();
			builder.Services.AddScoped<IDocumentParser, OpenXmlDocumentParser>();
            builder.Services.AddScoped<TrackChangesEngine>();

            builder.Services.AddScoped<CaseTemplateService>();

            builder.WebHost.UseSetting("dotnetRunMessages", "false");

            builder.Services.AddSingleton(sp =>
            {
                var connectionString = config["ServiceBusConnectionString"];
                return new ServiceBusClient(connectionString);
            });

            builder.Services.AddSingleton<BlobStorageService>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger);
            });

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

            builder.Services.AddSingleton<ISeekableStreamFactory, SeekableStreamFactory>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            
            var provider = new FileExtensionContentTypeProvider();
            provider.Mappings[".ftl"] = "text/plain";

            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = provider
            });

            //app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication(); // 1. Identify WHO the user is (Entra ID)

            // 2. ENRICH: Add Internal IDs and update cookie if missing
            app.UseMiddleware<TenantIdEnrichmentMiddleware>();

            app.UseAuthorization(); // 3. Decide WHAT they can do (Using the Internal IDs)

            app.MapHub<ChatHub>("/chathub");

            app.MapControllers();        // ✅ enables attribute routing
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
