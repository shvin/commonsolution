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
    public class ProcessCaseDairyEntry : WorkflowConfigurator
    {
        private readonly IStorageService _blobStorageService;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IOpenAIEmbeddingClient _openAIEmbeddingClient;
        private readonly IOpenAIClassificationClient _openAIClassificationClient;
        private readonly IOpenAIExtractEstimateClient _openAIExtractEstimateClient;
        private readonly IOpenAIExtractFNOLClient _openAIExtractFNOLClient;
        private readonly IDocumentExtractionStrategyFactory _strategyFactory;
        private readonly PineconeRagService _pineconeRagService;
        private readonly ILogger<ProcessCaseDairyEntry> _logger;
        private readonly IPdfService _pdfService;
        private readonly IPdfAnalysisService _pdfAnalysisService;
        private readonly IFileTypeDetector _fileTypeDetector;
        private readonly ILegalCaseService _legalCaseService;
        private readonly IDocumentSplitter _documentSplitter;
        private readonly IExtractionStrategyFactory _strategyFactory1;
        private readonly IDocumentExtractionLoggerService _documentExtractionLoggerService;
        private readonly IndexingStrategyFactory _indexingStrategyFactory;
        private readonly IOpenAIExtractCaseClient _openAIExtractCaseClient;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;

        public ProcessCaseDairyEntry(
            ILogger<ProcessCaseDairyEntry> logger,
            PineconeRagService pineconeRagService,
            IStorageService blobStorageService,
            IWorkflowAuditService workflowAuditService,
            IOpenAIEmbeddingClient openAIEmbeddingClient,
            IOpenAIClassificationClient openAIClassificationClient
            , IOpenAILegalCaseClient openAILegalCaseClient
            , IDocumentExtractionLoggerService documentExtractionLoggerService
            , IOpenAIExtractEstimateClient openAIExtractEstimateClient
            , IOpenAIExtractFNOLClient openAIExtractFNOLClient
            , IPdfAnalysisService pdfAnalysisService
            , IDocumentExtractionStrategyFactory strategyFactory
            , IOpenAIExtractCaseClient openAIExtractCaseClient
            , IFileTypeDetector fileTypeDetector
            , IDocumentSplitter documentSplitter
            , IExtractionStrategyFactory strategyFactory1
            , ILegalCaseService legalCaseService
            , IndexingStrategyFactory indexingStrategyFactory
            , IAIExecutionContextAccessor aiContextAccessor
            )
        {
            _openAILegalCaseClient = openAILegalCaseClient;
            _indexingStrategyFactory = indexingStrategyFactory;
            _documentExtractionLoggerService = documentExtractionLoggerService;
            _strategyFactory1 = strategyFactory1;
            _documentSplitter = documentSplitter;
            _pdfAnalysisService = pdfAnalysisService;
            _logger = logger;
            _openAIExtractCaseClient = openAIExtractCaseClient;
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
        public override string Name => nameof(ProcessCaseDairyEntry);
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
                    workflowDefinition.TargetEntityType);

            // Add commands
            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "SummarizeDiaryEntry":

                        workflow.AddStep(
                            step.Name,
                            new SummarizeLegalCaseDiaryEntry(
                            workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, workflowDefinition.TargetEntityId,
                            _workflowAuditService, _legalCaseService, _openAILegalCaseClient, _aiContextAccessor),
                            step.Inputs,
                            2,
                            commandNameOverride: step.Command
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
