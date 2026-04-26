using CS.Base.Entities.Workflow;
using CS.Base.Interfaces.Storage;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.Pinecone;
using CS.Services.ClassificationAI.Commands;
using CS.Services.DocumentAI.Commands;
using CS.Services.LegalGenie.Commands;
using CS.Services.LegalGenie.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CS.Base.Helpers.Workflow;
using CS.Services.DocumentExtraction.Commands;
using DocumentAnalysis.Interfaces;
using CS.Services.DocumentIndexing.Factory;
using DocumentPreProcessing.Commands;
using CS.Services.DocumentIndexing.Commands;
using CS.Services.Workflow.Models;
using DocumentPreProcessing.Services;
using CS.Services.DocumentExtraction.Services;
using System.IO.Pipelines;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Workflow;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.DocumentAnalysis;

namespace CS.Worker.Workflow.Workflows
{
    public class CreateCaseFromDocument : WorkflowConfigurator
    {
        private readonly IStorageService _blobStorageService;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IOpenAIEmbeddingClient _openAIEmbeddingClient;
        private readonly IOpenAIClassificationClient _openAIClassificationClient;
        private readonly IOpenAIExtractEstimateClient _openAIExtractEstimateClient;
        private readonly IOpenAIExtractFNOLClient _openAIExtractFNOLClient;
        private readonly IDocumentExtractionStrategyFactory _strategyFactory;
        private readonly PineconeRagService _pineconeRagService;
        private readonly ILogger<CreateCaseFromDocument> _logger;
        private readonly IPdfService _pdfService;
        private readonly IPdfAnalysisService _pdfAnalysisService;
        private readonly IFileTypeDetector _fileTypeDetector;
        private readonly ILegalCaseService _legalCaseService;
        private readonly IDocumentSplitter _documentSplitter;
        private readonly IExtractionStrategyFactory _strategyFactory1;
        private readonly IDocumentExtractionLoggerService _documentExtractionLoggerService;
        private readonly IndexingStrategyFactory _indexingStrategyFactory;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;

        public CreateCaseFromDocument(
            ILogger<CreateCaseFromDocument> logger,
            PineconeRagService pineconeRagService,
            IStorageService blobStorageService,
            IWorkflowAuditService workflowAuditService,
            IOpenAIEmbeddingClient openAIEmbeddingClient,
            IOpenAIClassificationClient openAIClassificationClient
            , IDocumentExtractionLoggerService documentExtractionLoggerService
            , IOpenAIExtractEstimateClient openAIExtractEstimateClient
            , IOpenAIExtractFNOLClient openAIExtractFNOLClient
            , IPdfAnalysisService pdfAnalysisService
            , IDocumentExtractionStrategyFactory strategyFactory
            , IOpenAILegalCaseClient openAILegalCaseClient
            , IFileTypeDetector fileTypeDetector
            , IDocumentSplitter documentSplitter
            , IExtractionStrategyFactory strategyFactory1
            , ILegalCaseService legalCaseService
            , IndexingStrategyFactory indexingStrategyFactory
            , IAIExecutionContextAccessor aiContextAccessor
            )
        {
            _indexingStrategyFactory = indexingStrategyFactory;
            _documentExtractionLoggerService = documentExtractionLoggerService;
            _strategyFactory1 = strategyFactory1;
            _documentSplitter = documentSplitter;
            _pdfAnalysisService = pdfAnalysisService;
            _logger = logger;
            _openAILegalCaseClient = openAILegalCaseClient;
            _blobStorageService = blobStorageService;
            _workflowAuditService = workflowAuditService;
            _openAIEmbeddingClient = openAIEmbeddingClient;
            _openAIClassificationClient = openAIClassificationClient;
            _strategyFactory = strategyFactory;
            _openAIExtractEstimateClient = openAIExtractEstimateClient;
            _openAIExtractFNOLClient = openAIExtractFNOLClient;
            _legalCaseService = legalCaseService;
            _pineconeRagService = pineconeRagService;
            _fileTypeDetector = fileTypeDetector;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(CreateCaseFromDocument);
        public override async Task ConfigureAsync(
            CommandWorkflow workflow,
            WorkflowDefinition workflowDefinition,
            WorkflowContext context,
            IServiceProvider serviceProvider,
            string workflowExecutionPublicId)
        {
            _logger.LogInformation(
                $"Configure workflow. Adding Commands = {workflowDefinition.Steps.Count}");

            WorkflowTarget target = 
                new WorkflowTarget(
                    workflowDefinition.TargetEntityType, 
                    workflowDefinition.TargetEntityId);

            // Add commands
            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name/*step.Command*/)
                {
                    case "DocumentAnalysis":

                        var extractInputs1 = step.Inputs;
                        var blobPath = step.GetInput("BlobPath");/*extractInputs1.GetProperty("BlobPath").GetString();*/
                        var fileName = step.GetInput("BlobFileName"); /*extractInputs1.GetProperty("FileName").GetString();*/
                        var provider = step.GetInput("Provider") ?? "azure"; /*extractInputs1.TryGetProperty("Provider", out JsonElement providerEl1)
                            ? providerEl1.GetString() ?? "azure"
                            : "azure";*/

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);
                        
                        /*workflow.AddCommand(new DocumentAnalysisCommand(
                            workflowDefinition.SaaSTenantId, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _pdfAnalysisService, _fileTypeDetector));*/
                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new DocumentAnalysisCommand(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _pdfAnalysisService, _fileTypeDetector, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            1,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    /*case "DocumentPreProcessing":

                        *//*workflow.AddCommand(new DocumentPreProcessingCommand(
                            workflowDefinition.SaaSTenantId, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _documentSplitter)
                        );*//*
                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new DocumentPreProcessingCommand(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _documentSplitter, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            2,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;*/

                    case "DocumentExtraction":

                       /* workflow.AddCommand(new DocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _strategyFactory1, _documentExtractionLoggerService)
                        );*/
                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new DocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, _strategyFactory1, _documentExtractionLoggerService, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            3,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    case "DocumentIndexing":
                        
                        /*workflow.AddCommand(new IndexDocumentCommand(
                            workflowDefinition.SaaSTenantId, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, workflowDefinition.TargetEntityId, _indexingStrategyFactory)
                        );*/
                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new IndexDocumentCommand(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                            _blobStorageService, workflowDefinition.TargetEntityId, _indexingStrategyFactory, _legalCaseService, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            4,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    case "CreateCase":

                        /*workflow.AddCommand(new CreateCaseFromTextCommand(
                            workflowDefinition.SaaSTenantId, workflowExecutionPublicId
                            , workflowDefinition.TargetEntityId
                            , _workflowAuditService, _openAIExtractCaseClient, _legalCaseService, _pineconeRagService)
                        );*/
                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new CreateCaseFromTextCommand(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId
                            , workflowDefinition.TargetEntityId
                            , _workflowAuditService, _openAILegalCaseClient, _blobStorageService, _legalCaseService, _pineconeRagService, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            5,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    case "ClassifyDocument":

                        workflow.AddStep(
                            step.Name,                                       // "DocumentAnalysis"
                            new OpenAIClassificationCommand(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId
                                , "Classify Document", workflowDefinition.TargetEntityId, _workflowAuditService
                                , _openAIClassificationClient, _aiContextAccessor),// actual command instance
                            step.Inputs,                                     // pass JSON inputs
                            5,                                      // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    case "AnalyzeCase":

                        workflow.AddStep(
                            step.Name,
                            new CaseAnalysis(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId 
                                , workflowDefinition.TargetEntityId 
                                , _workflowAuditService, _openAILegalCaseClient, 
                                _blobStorageService, _legalCaseService, _pineconeRagService, _aiContextAccessor),
                            step.Inputs,                                     // pass JSON inputs
                            5,                                              // optional for now
                            commandNameOverride: step.Command                // <- THIS IS THE FIX
                        );
                        break;

                    default:
                        // Optionally log unknown commands
                        break;
                }
            }
        }
        
        static async Task<string> getStepPublicId(IWorkflowAuditService workflowAuditService, string saasTenantId, string stepName)
        {
            WorkflowStep workflowExecutionStepEntity =
                            await workflowAuditService.GetWorkflowStepByStepName(saasTenantId, stepName);

            return workflowExecutionStepEntity.PublicId;
        }
    }
}
