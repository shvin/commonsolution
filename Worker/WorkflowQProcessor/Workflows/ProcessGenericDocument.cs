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
using CS.Services.DocumentPreProcessing.Commands;
using Microsoft.Graph.Drives.Item.Items.Item.GetActivitiesByIntervalWithStartDateTimeWithEndDateTimeWithInterval;
using CS.Base.Interfaces.DocumentAnalysis;
using DocumentAnalysis.Factory;
using CS.Services.DocumentAnalysis.Commands;

namespace CS.Worker.Workflow.Workflows
{
    public class ProcessGenericDocument : WorkflowConfigurator
    {
        private readonly IStorageService _blobStorageService;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IDocumentExtractionStrategyFactory _strategyFactory;
        private readonly ILogger<IndexDocument> _logger;
        private readonly IDocumentAnalyzerFactory _documentAnalyzerFactory;
        private readonly IFileTypeDetector _fileTypeDetector;
        private readonly IDocumentSplitter _documentSplitter;
        private readonly IExtractionStrategyFactory _strategyFactory1;
        private readonly IDocumentExtractionLoggerService _documentExtractionLoggerService;
        private readonly IndexingStrategyFactory _indexingStrategyFactory;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        private readonly IDocumentPreProcessorFactory _documentPreProcessorFactory;

        public ProcessGenericDocument(
            IndexingStrategyFactory indexingStrategyFactory
            , IDocumentExtractionLoggerService documentExtractionLoggerService
            , IExtractionStrategyFactory strategyFactory1
            , IDocumentSplitter documentSplitter
            , IDocumentAnalyzerFactory documentAnalyzerFactory
            , ILogger<IndexDocument> logger
            , IStorageService blobStorageService
            , IWorkflowAuditService workflowAuditService
            , IDocumentExtractionStrategyFactory strategyFactory
            , IFileTypeDetector fileTypeDetector
            , IAIExecutionContextAccessor aiContextAccessor
            , IDocumentPreProcessorFactory documentPreProcessorFactory
            )
        {
            _indexingStrategyFactory = indexingStrategyFactory;
            _documentExtractionLoggerService = documentExtractionLoggerService;
            _strategyFactory1 = strategyFactory1;
            _documentSplitter = documentSplitter;
            _documentAnalyzerFactory = documentAnalyzerFactory;
            _logger = logger;
            _blobStorageService = blobStorageService;
            _workflowAuditService = workflowAuditService;
            _strategyFactory = strategyFactory;
            _fileTypeDetector = fileTypeDetector;
            _aiContextAccessor = aiContextAccessor;
            _documentPreProcessorFactory = documentPreProcessorFactory;
        }
        public override string Name => nameof(ProcessGenericDocument);
        public override async Task ConfigureAsync(
            CommandWorkflow workflow, WorkflowDefinition workflowDefinition, WorkflowContext context,
            IServiceProvider serviceProvider, string workflowExecutionPublicId)
        {
            _logger.LogInformation($"Configure workflow. Adding Commands = {workflowDefinition.Steps.Count}");

            WorkflowTarget target = new WorkflowTarget(workflowDefinition.TargetEntityType, workflowDefinition.TargetEntityId);

            // Add commands
            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "AnalyzeGenericDocument":

                        var blobPath = step.GetInput("BlobPath");
                        var fileName = step.GetInput("BlobFileName");
                        var provider = step.GetInput("Provider") ?? "azure";

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);
                        
                        workflow.AddStep(
                            step.Name,
                            new AnalyzeGenericDocument(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                                _blobStorageService, _documentAnalyzerFactory, _fileTypeDetector, _aiContextAccessor),
                            step.Inputs, 1, commandNameOverride: step.Command);
                        break;

                    case "PreProcessGenericDocument":

                        workflow.AddStep(
                            step.Name,
                            new PreProcessGenericDocument(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                                _blobStorageService, _documentSplitter, _aiContextAccessor, _documentPreProcessorFactory),
                            step.Inputs, 2, commandNameOverride: step.Command);
                        break;

                    case "ExtractGenericDocument":

                        workflow.AddStep(
                            step.Name,
                            new ExtractGenericDocument(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService, 
                                _blobStorageService, _strategyFactory1, _documentExtractionLoggerService, _aiContextAccessor),
                            step.Inputs, 3, commandNameOverride: step.Command);
                        break;

                    case "IndexGenericDocument":

                        string _targetEntityId = workflowDefinition.TargetEntityId;

                        if (workflowDefinition.Type == Base.Enums.WorkflowType.ProcessGenericDocument)
                            _targetEntityId = workflowDefinition.ReferenceId;

                        workflow.AddStep(
                            step.Name,
                            new IndexGenericDocument(
                                workflowDefinition.SaaSTenantId, target, workflowExecutionPublicId, _workflowAuditService,
                                _blobStorageService, _targetEntityId, _indexingStrategyFactory, _aiContextAccessor),
                            step.Inputs, 4, commandNameOverride: step.Command);
                        break;

                    default:
                        // Optionally log unknown commands
                        break;
                }
            }
        }
    }
}
