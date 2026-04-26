using Azure.AI.FormRecognizer.DocumentAnalysis;
using Azure;
using Azure.Data.Tables;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using CS.Infra.AzureAI.DocumentExtraction;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Repository;
using CS.Infrastructure.AzureTableStorage.Services;
using CS.Services.DocumentAI.Factory;
using Microsoft.Azure.WebJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models.ExternalConnectors;
using CS.Infra.AzureStorage.Services;
using CS.Base.Interfaces.Storage;
using CS.Base.Domain.DocumentAI.Interfaces;
using CS.Base.Settings;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Clients;
using CS.Infrastructure.Http.Interfaces;
using CS.Infrastructure.Http.Services;
using CS.Services.LegalGenie.Services;
using CS.Infra.Pinecone;
using CS.Services.SaaS.Interfaces;
using CS.Services.SaaS.Services;
using CS.Infrastructure.Http.Entities;
using CS.Infra.AzureDocIntel;
using CS.Services.DocumentExtraction.Strategy;
using CS.Base.Helpers.Streams.Interfaces;
using CS.Base.Helpers.Streams.Services;
using CS.Services.DocumentExtraction.Services;
using CS.Services.DocumentIndexing.Factory;
using CS.Services.DocumentIndexing.Strategy;
using CS.Services.DocumentPreProcessing.Services;
using DocumentAnalysis.Interfaces;
using DocumentAnalysis.Services;
using DocumentPreProcessing.Services;
using CS.Worker.Workflow.Factory;
using CS.Worker.Workflow.Workflows;
using CS.Base.Interfaces.Workflow;
using CS.Base.Interfaces.Pdf;
using IWorkflowAuditService = CS.Base.Interfaces.Workflow.IWorkflowAuditService;
using WrkflowEngine = CS.Services.Workflow.WorkflowEngine;
using CS.Services.Workflow;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Services.Workflow.Implementations;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Services.AzureTableStorage.Services;
using CS.Base.Interfaces.Logging;
using CS.Services.Logging.Implementations;
using CS.Base.Domain.Workflow;
using System.Text.Json;
using System.Text.Json.Serialization;
using CS.Services.LegalGenie.Workflow;
using CS.Services.LegalGenie.Utilities;
using CS.Worker.Workflow.Helpers;
using CS.Infrastructure.LLM;
using CS.Base.Domain.OpenAI;
using SixLabors.ImageSharp;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Infra.OpenAI.Helpers;
using CS.Base.Interfaces.AzureDocIntel;
using CS.Infra.AzureDocIntel.Helpers;
using CS.Base.Interfaces.Common;
using CS.Infrastructure.Common.Services;
using CS.Base.Domain.AzureDocIntel;
using Microsoft.Extensions.Options;
using CS.Base.Domain.Billing.Interfaces;
using CS.Billing.Services;
using CS.Services.DocumentAI.Workflow;
using CS.Services.DocumentAI.Services;
using CS.Services.DocumentIndexing.Commands;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Infra.MicrosoftDocument.Analyzers;
using DocumentAnalysis.Factory;
using CS.Services.DocumentPreProcessing.Factory;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Infra.MicrosoftDocument.Strategy;
using CS.Infra.MicrosoftDocument.Processors;
using CS.Infra.Pdf.Processors;
using CS.Infra.Pdf.Analyzers;
using CS.Infra.Pdf.Services;
using CS.Services.PDF.Services;
using CS.Infra.TXT.Strategy;
using CS.Worker.WorkflowQProcessor.QMessageHandlers;
using DocxOpenXmlExtractionStrategy = CS.Infra.MicrosoftDocument.Strategy.DocxOpenXmlExtractionStrategy;
using DocumentAnalyzerFactory = DocumentAnalysis.Factory.DocumentAnalyzerFactory;

namespace CS.Worker.Workflow
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = new HostBuilder();
            Console.WriteLine("hello...dummy...to trigger githhub workflow");
            builder.ConfigureHostConfiguration(config =>
            {
                // Needed so ASPNETCORE_ENVIRONMENT is available early
                config.AddEnvironmentVariables(prefix: "ASPNETCORE_");
            });

            string storageConnectionString = "DefaultEndpointsProtocol=https;AccountName=mylexpilotindiaprd;AccountKey=yloU0Ic5zhj4IlmwmR/lcky/mL9/FaMX92Lz3VnJG3bCCpwgeeTfp6WXmyVB126t6MJ5R9i1sHFI+AStq+aIFA==;EndpointSuffix=core.windows.net";
            string blobContainerName = "config";
            string appName = "mylexpilot";

            builder.ConfigureAppConfiguration((ctx, config) =>
            {
                // IMPORTANT: remove defaults if you don’t want them
                config.Sources.Clear();

                var env = ctx.HostingEnvironment.EnvironmentName;

                // 🔑 Bootstrap-only value (same as MVC)
                var tempConfig = config.Build();

                // 1️⃣ Shared config (always)
                config.Add(new AzureBlobConfigurationSource
                {
                    ConnectionString = storageConnectionString,
                    ContainerName = blobContainerName,
                    BlobName = $"{appName}.appsettings.worker.shared.json"
                });

                // 2️⃣ Env-specific config (overrides shared)
                config.Add(new AzureBlobConfigurationSource
                {
                    ConnectionString = storageConnectionString,
                    ContainerName = blobContainerName,
                    BlobName = $"{appName}.appsettings.worker.{env}.json"
                });

                // 3 Shared cloud services config (pricing, AI, infra)
                config.Add(new AzureBlobConfigurationSource
                {
                    ConnectionString = storageConnectionString,
                    ContainerName = blobContainerName,
                    BlobName = $"{appName}.appsettings.worker.shared.cloudservices.json"
                });

                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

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
                b.AddServiceBus(sbOptions =>
                {
                    // We manually complete the message in WorkflowQueueProcessor
                    // So the SDK must not auto-complete early.
                    sbOptions.AutoCompleteMessages = false;

                    // Critical: allow long workflows (20–30 mins)
                    sbOptions.MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(10);

                    // Max parallel workflow processing
                    sbOptions.MaxConcurrentCalls = 8;

                    // Prevent lock-renew attempts after message completion
                    //sbOptions.PrefetchCount = 0;
                    // This stops Service Bus from grabbing messages early and losing locks for long jobs.
                    // Major cause of phantom RenewLock errors.
                    /* Explicitly setting this to 0 can sometimes interfere with how the internal ServiceBusReceiver 
                     * buffers messages and manages the locking timeline, specifically when combined with 
                     * high MaxAutoLockRenewalDuration. 
                     */
                });
            });
            builder.ConfigureServices((context, services) =>
            {
                var config = context.Configuration;

                /*Console.WriteLine("=== CONFIG SNAPSHOT AT STARTUP ===");
                Console.WriteLine($"ENV = {context.HostingEnvironment.EnvironmentName}");
                Console.WriteLine($"ServiceBus:QueueName = {config["ServiceBus:QueueName"]}");
                Console.WriteLine($"ServiceBus:ConnectionString set = {!string.IsNullOrEmpty(config["ServiceBus:ConnectionString"])}");*/

                // Register workflow-related services
                services.AddSingleton(
                    new TableServiceClient(
                        context.Configuration["AzureStorageConnectionString"]));

                // ✅ Generic Azure Table Repository setup
                services.AddScoped<ITableRepositoryFactory, TableRepositoryFactory>();
                services.AddScoped<IDynamicTableUnitOfWork, DynamicTableUnitOfWork>();
                services.AddScoped(typeof(IEntityService<>), typeof(EntityService<>));

                services.AddScoped<IDocumentEntityService, DocumentEntityService>();

                services.AddScoped<ILegalCaseService, LegalCaseService>();
                //services.AddScoped<IClaimService, ClaimService>();

                // Workflow Configurators
                /*services.AddScoped<CreateCaseFromDocumentWorkflowConfigurator>();
                services.AddScoped<AnalyzeClaimEstimate>();
                services.AddScoped<CreateClaimFromFNOLDocument>();
                services.AddScoped<IndexPolicyDocument>();*/
                services.AddScoped<CreateCaseFromDocument>();
                services.AddScoped<IndexDocument>();
                services.AddScoped<IndexGenericDocument>();
                services.AddScoped<ProcessCaseDairyEntry>();
                services.AddScoped<ProcessGenericDocument>();

                services.Configure<AzureSearchSettings>(context.Configuration.GetSection("AzureSearch"));
                /*services.AddScoped<IndexCaseDiaryEntry>();*/

                // Workflow Factory
                services.AddSingleton<IWorkflowConfiguratorFactory, WorkflowConfiguratorFactory>();

                services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();                

                services.AddSingleton(new ServiceBusClient(context.Configuration["ServiceBus:ConnectionString"]));

                // 🔐 Blob Storage service with injected logger
                /*services.AddSingleton<IStorageService, BlobStorageService>(provider =>
                {
                    var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                    return new BlobStorageService(
                        config["AzureBlob:ConnectionString"],
                        config["AzureBlob:Container"],
                        logger
                    );
                });*/
                services.AddSingleton<IStorageService, BlobStorageService>(provider =>
                {
                    var config = provider.GetRequiredService<IConfiguration>(); // 🔑 get from provider
                    var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();

                    return new BlobStorageService(
                        config["Azure:Blob:ConnectionString"],
                        config["Azure:Blob:ContainerName"],
                        logger
                    );
                });

                services.AddHttpClient<CSHttpClient>()
                .AddTypedClient<ICSHttpClient>((httpClient, sp) =>
                {
                    var logService = sp.GetRequiredService<IEntityService<HttpLogEntity>>();
                    var logger = sp.GetRequiredService<ILogger<CSHttpClient>>();
                    return new CSHttpClient(httpClient, logService, logger);
                });

                services.AddScoped<ISeekableStreamFactory, SeekableStreamFactory>();
                services.AddScoped<IPdfService, ITextPdfService>();

                services.Configure<OpenAISettings>(context.Configuration.GetSection("OpenAI"));
                services.AddScoped<IOpenAIEmbeddingClient, OpenAIEmbeddingClient>();
                /*This tells the DI container:
                 * OpenAIEmbeddingClient is a normal service with dependencies on:
                 * ICSHttpClient (which is provided via AddHttpClient)
                 * IConfiguration (built-in with HostBuilder) 
                 */
                services.AddScoped<IOpenAIClassificationClient, OpenAIClassificationClient>();
                services.AddScoped<IOpenAIExtractCaseClient, OpenAIExtractCaseClient>();
                services.AddScoped<IOpenAIExtractEstimateClient, OpenAIExtractEstimateClient>();
                //services.AddScoped<IOpenAIValidateEstimateClient, OpenAIValidateEstimateClient>();
                services.AddScoped<IOpenAIExtractFNOLClient, OpenAIExtractFNOLClient>();

                services.AddScoped<IOpenAILegalCaseClient, OpenAILegalCaseClient>();

                // 🧠 Form Recognizer
                services.AddSingleton(new DocumentAnalysisClient(
                    new Uri(config["FormRecognizer:Endpoint"]),
                    new AzureKeyCredential(config["FormRecognizer:Key"])
                ));

                // 🧠 Document Intelligence REST Client (Markdown-capable)
                services.AddSingleton<DocIntelRestClient>(sp =>
                {
                    var http = sp.GetRequiredService<ICSHttpClient>();
                    var config = sp.GetRequiredService<IConfiguration>();

                    return new DocIntelRestClient(
                        http: http,
                        endpoint: config["FormRecognizer:Endpoint"],
                        apiKey: config["FormRecognizer:Key"]
                    );
                });

                services.AddScoped<PineconeRagService>();

                // 📤 Document Extraction Services
                services.AddSingleton<AzureDocumentExtraction>();
                services.AddSingleton<IDocumentExtractionService>(p => p.GetRequiredService<AzureDocumentExtraction>());

                // 🔁 Strategy Factory
                services.AddSingleton<IDocumentExtractionStrategyFactory, DocumentExtractionStrategyFactory>();

                // ---------------------------------------------------------
                // 👇 Document Extraction
                // ---------------------------------------------------------

                // ---------------------------------------------------------
                // 👇 1. Core Models / Factories
                // ---------------------------------------------------------
                services.AddScoped<IExtractionStrategyFactory, ExtractionStrategyFactory>();

                // ---------------------------------------------------------
                // 👇 2. Strategy Implementations (Concrete Extractors)
                // ---------------------------------------------------------
                // iText extractor
                services.AddScoped<ITextExtractionStrategy>();
                // Azure Document Intelligence Layout extractor
                services.AddScoped<AzureDocumentIntelExtractionStrategy>();
                // Txt extractor
                services.AddScoped<TxtDocumentExtractionStrategy>();

                // ---------------------------------------------------------
                // 👇 3. Strategy Interface Map (All implement IDocumentExtractionStrategy)
                // ---------------------------------------------------------
                // This ensures all strategies can be resolved when needed
                // (Used only if you want to retrieve "all strategies")
                services.AddScoped<IDocumentExtractionStrategy>(sp =>
                    sp.GetRequiredService<ITextExtractionStrategy>());
                services.AddScoped<IDocumentExtractionStrategy>(sp =>
                    sp.GetRequiredService<AzureDocumentIntelExtractionStrategy>());
                services.AddScoped<IDocumentExtractionStrategy>(sp =>
                    sp.GetRequiredService<TxtDocumentExtractionStrategy>());

                // ---------------------------------------------------------
                // 👇 4. Logger
                // ---------------------------------------------------------
                services.AddScoped<IDocumentExtractionLoggerService, DocumentExtractionLoggerService>();

                // ---------------------------------------------------------
                // 👇 4. Logger
                // ---------------------------------------------------------
                services.AddScoped<IDocumentExtractionLoggerService, DocumentExtractionLoggerService>();

                services.AddScoped<ISeekableStreamFactory, SeekableStreamFactory>();

                // ✅ PDF Services
                services.AddScoped<IPdfService, PdfService>();

                // ✅ Document Analysis
                services.AddScoped<IFileTypeDetector, FileTypeDetector>();
                services.AddScoped<IPdfAnalysisService, PdfAnalysisService>();

                // ✅ Document PreProcessing
                services.AddScoped<IBatchGroupingService, BatchGroupingService>();
                services.AddScoped<IPdfSplitter, PdfSplitter>();
                services.AddScoped<IDocumentSplitter, DocumentSplitter>();

                services.AddSingleton(new AzureDocIntelWrapperOptions
                {
                    Endpoint = new Uri("https://cag-docintel.cognitiveservices.azure.com"),
                    ApiKey = "53pzaxAeoOzNkzxK8TZFvhboucN0C9W1SbfDewo5vVRkdGn4Yuk1JQQJ99BKACYeBjFXJ3w3AAALACOGUEIY",
                    MaxRetries = 4,
                    BaseDelay = TimeSpan.FromSeconds(1)
                });

                services.AddScoped<ADIWrapper>();

                // ---------------------------------------------------------------------
                // Indexing Strategies
                // ---------------------------------------------------------------------
                services.AddScoped<PineconeIndexingStrategy>();
                //services.AddScoped<AzureSearchIndexingStrategy>();

                // ---------------------------------------------------------------------
                // Strategy Factory
                // ---------------------------------------------------------------------
                services.AddScoped<IndexingStrategyFactory>();

                services.AddSingleton<WrkflowEngine>();
                services.AddScoped<IWorkflowConfiguratorFactory, WorkflowConfiguratorFactory>(); // Queue only

                services.AddScoped<IPipelineActivityLogger, PipelineActivityLogger>();

                services.AddSingleton(provider =>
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

                services.AddSingleton<IWorkflowNextStepService, JsonWorkflowNextStepService>();

                services.AddScoped<IWorkflowTargetStatusHandler, LegalCaseWorkflowStatusHandler>();
                services.AddScoped<IWorkflowTargetStatusHandler, LegalCaseDiaryEntryWorkflowStatusHandler>();
                services.AddScoped<IWorkflowTargetStatusHandler, DocumentChatAttachmentWorkflowStatusHandler>();
                services.AddScoped<IWorkflowTargetStatusResolver, WorkflowTargetStatusResolver>();

                services.AddSingleton<IWorkflowOrchestrator, WorkflowOrchestrator>();

                services.AddScoped<IDocumentChatService, DocumentChatService>();

                services.AddScoped<CasePromotionService>();

                /*var openAIPricing = new OpenAIPricingSettings
                {
                    Pricing = new Dictionary<string, OpenAIModelPricing>
                    {
                        ["gpt-4o"] = new()
                        {
                            InputPer1M = 5.0d,
                            CachedInputPer1M = 2.5d,
                            OutputPer1M = 15.0d
                        },
                        ["gpt-4o-mini"] = new()
                        {
                            InputPer1M = 0.15d,
                            CachedInputPer1M = 0.075d,
                            OutputPer1M = 0.6d
                        },
                        ["text-embedding-3-large"] = new()
                        {
                            InputPer1M = 0.13d,
                            CachedInputPer1M = 0.0d,
                            OutputPer1M = 0.0d
                        }
                    }
                };*/

                services.AddSingleton<IAIExecutionContextAccessor, AIExecutionContextAccessor>();

                services.AddOptions<Dictionary<string, OpenAIModelPricing>>()
                .Bind(config.GetSection("OpenAI:Pricing"))
                .Validate(d => d.Count > 0, "OpenAI pricing configuration is missing or empty").ValidateOnStart();

                /*services.Configure<OpenAIPricingSettings>(options =>
                {
                    options.Pricing = openAIPricing.Pricing;
                });*/

                services.AddOptions<DocumentIntelligencePricingSettings>()
                .Bind(config.GetSection("AzureDocumentIntelligence"))
                .Validate(o =>
                {
                    if (!o.Pricing.ContainsKey("S0"))
                        throw new OptionsValidationException(
                            nameof(DocumentIntelligencePricingSettings),
                            typeof(DocumentIntelligencePricingSettings),
                            new[] { "S0 pricing missing" });

                    var s0 = o.Pricing["S0"];

                    if (!s0.Read.Any())
                        throw new OptionsValidationException(
                            nameof(DocumentIntelligencePricingSettings),
                            typeof(DocumentIntelligencePricingSettings),
                            new[] { "S0.Read pricing missing" });

                    if (!s0.Prebuilt.Any())
                        throw new OptionsValidationException(
                            nameof(DocumentIntelligencePricingSettings),
                            typeof(DocumentIntelligencePricingSettings),
                            new[] { "S0.Prebuilt pricing missing" });

                    return true;
                })
                .ValidateOnStart();

                services.AddSingleton<IOpenAICostCalculator, OpenAICostCalculator>();
                services.AddSingleton<IOpenAIUsageTracker, OpenAIUsageTracker>();

                services.AddSingleton<IDocumentIntelligenceCostCalculator, DocumentIntelligenceCostCalculator>();

                services.AddSingleton<IProcessingUsageTracker, ProcessingUsageTracker>();

                services.AddScoped<ITenantBalanceService, TenantBalanceService>();
                services.AddScoped<IUsageLogger, UsageLogger>();

                services.AddScoped<ITenantWalletService, TenantWalletService>();

                /* Document Processing : Analysis */
                services.AddSingleton<IDocumentAnalyzer, DocxAnalyzer>();
                services.AddSingleton<IDocumentAnalyzer, PdfAnalyzer>();
                services.AddSingleton<IDocumentAnalyzerFactory, DocumentAnalyzerFactory>();

                /* Document Processing : PreProcess */
                services.AddSingleton<IDocumentPreProcessor, DocxPreProcessor>();
                services.AddSingleton<IDocumentPreProcessor, PdfPreProcessor>();
                services.AddSingleton<IDocumentPreProcessorFactory, DocumentPreProcessorFactory>();

                /* Document Processing : Extraction */
                services.AddSingleton<IDocxExtractionStrategy, DocxOpenXmlExtractionStrategy>();

                services.AddSingleton<WorkflowMessageHandler>();

                var sp = services.BuildServiceProvider();
                var test = sp.GetService<IDocumentExtractionStrategyFactory>();
                Console.WriteLine(test == null ? "❌ Factory not registered" : "✅ Factory registered");


            });

            var host = builder.Build();
            var config = host.Services.GetRequiredService<IConfiguration>();

            /*Console.WriteLine($"Listening on queue = {config["ServiceBus:QueueName"]}");*/

            await host.RunAsync();
        }
    }
}