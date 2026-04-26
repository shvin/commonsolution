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
/*using CS.Services.ClaimsGenie.Interfaces;
using CS.Services.ClaimsGenie.Services;*/
using DocumentAnalysis.Interfaces;
using DocumentAnalysis.Services;
using CS.Services.PDF.Services;
using CS.Base.Helpers.Streams.Interfaces;
using CS.Base.Helpers.Streams.Services;
using CS.Infrastructure.Http.Entities;
using CS.Services.DocumentPreProcessing.Services;
using DocumentPreProcessing.Services;
using CS.Services.DocumentExtraction.Services;
using CS.Services.DocumentExtraction.Strategy;
using CS.Infra.AzureDocIntel;
using CS.Services.DocumentIndexing.Factory;
using CS.Services.DocumentIndexing.Strategy;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.Workflow;
using CS.Services.Workflow;
using CS.Base.Interfaces.LegalGENIE;
using CS.Services.AzureTableStorage.Services;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Base.Interfaces.SaaS;

namespace CS.Services.Shared.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddWorkflowEngineCore(this IServiceCollection services, IConfiguration config)
        {
            // ✅ Azure Storage / Table
            services.AddSingleton(new TableServiceClient(config["AzureStorageConnectionString"]));
            services.AddScoped<ITableRepositoryFactory, TableRepositoryFactory>();
            services.AddScoped<IDynamicTableUnitOfWork, DynamicTableUnitOfWork>();
            services.AddScoped(typeof(IEntityService<>), typeof(EntityService<>));

            services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();

            services.AddScoped<IDocumentEntityService, DocumentEntityService>(); 

            // ✅ Domain services
            services.AddScoped<ILegalCaseService, LegalCaseService>();
            /*services.AddScoped<IClaimService, ClaimService>();*/

            // ✅ Audit + Users
            /*services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();*/

            // ✅ Blob Storage
            services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });

            // ✅ HTTP + OpenAI clients
            /*services.AddHttpClient<ICSHttpClient, CSHttpClient>();*/

            services.AddHttpClient<CSHttpClient>()
                .AddTypedClient<ICSHttpClient>((httpClient, sp) =>
                {
                    var logService = sp.GetRequiredService<IEntityService<HttpLogEntity>>();
                    var logger = sp.GetRequiredService<ILogger<CSHttpClient>>();
                    return new CSHttpClient(httpClient, logService, logger);
                });

            services.Configure<OpenAISettings>(config.GetSection("OpenAI"));
            services.AddScoped<IOpenAIEmbeddingClient, OpenAIEmbeddingClient>();
            services.AddScoped<IOpenAIClassificationClient, OpenAIClassificationClient>();
            services.AddScoped<IOpenAIExtractCaseClient, OpenAIExtractCaseClient>();
            services.AddScoped<IOpenAIExtractEstimateClient, OpenAIExtractEstimateClient>();
            /*services.AddScoped<IOpenAIValidateEstimateClient, OpenAIValidateEstimateClient>();*/
            services.AddScoped<IOpenAIExtractFNOLClient, OpenAIExtractFNOLClient>();
            services.AddScoped<IOpenAIClaimsClient, OpenAIClaimsClient>();

            services.AddScoped<IFeatureUsageService, FeatureUsageService>();

            // ✅ Form Recognizer
            services.AddSingleton(new DocumentAnalysisClient(
                new Uri(config["FormRecognizer:Endpoint"]),
                new AzureKeyCredential(config["FormRecognizer:Key"])
            ));

            // 🧠 Document Intelligence REST Client (Markdown-capable)
            services.AddScoped<DocIntelRestClient>(sp =>
            {
                var http = sp.GetRequiredService<ICSHttpClient>();
                var config = sp.GetRequiredService<IConfiguration>();

                return new DocIntelRestClient(
                    http: http,
                    endpoint: config["FormRecognizer:Endpoint"],
                    apiKey: config["FormRecognizer:Key"]
                );
            });

            // ✅ Pinecone + extraction
            services.AddScoped<PineconeRagService>();
            services.AddSingleton<AzureDocumentExtraction>();
            services.AddSingleton<IDocumentExtractionService>(p => p.GetRequiredService<AzureDocumentExtraction>());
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

            // ---------------------------------------------------------
            // 👇 3. Strategy Interface Map (All implement IDocumentExtractionStrategy)
            // ---------------------------------------------------------
            // This ensures all strategies can be resolved when needed
            // (Used only if you want to retrieve "all strategies")
            services.AddScoped<IDocumentExtractionStrategy>(sp =>
                sp.GetRequiredService<ITextExtractionStrategy>());
            services.AddScoped<IDocumentExtractionStrategy>(sp =>
                sp.GetRequiredService<AzureDocumentIntelExtractionStrategy>());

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

            return services;
        }
        public static IServiceCollection AddWorkflowQueueWorker(this IServiceCollection services, IConfiguration config)
        {
            // ✅ Service Bus
            services.AddSingleton(new ServiceBusClient(config["ServiceBus:ConnectionString"]));

            return services;
        }
    }
}
