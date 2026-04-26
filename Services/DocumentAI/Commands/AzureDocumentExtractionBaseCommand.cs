using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentAI.Interfaces;
using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Exceptions;
using CS.Infra.OpenAI.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Commands
{
    public abstract class AzureDocumentExtractionBaseCommand : BaseCommand
    {
        private readonly IDocumentExtractionService _docExtractionService;
        private readonly IDocumentExtractionStrategyFactory _strategyFactory;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly string _stepDescription;
        private readonly IStorageService _blobStorageService;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public AzureDocumentExtractionBaseCommand(
              string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string stepDescription
            , IDocumentExtractionStrategyFactory strategyFactory
            , IWorkflowAuditService workflowAuditService
            , IStorageService blobStorageService
            , IAIExecutionContextAccessor aiContextAccessor)
        : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _strategyFactory = strategyFactory;
            _stepDescription = stepDescription;
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _blobStorageService = blobStorageService;
            _aiContextAccessor = aiContextAccessor;
        }

        public override string Name => nameof(AzureDocumentExtractionCommand);

        public override string Description => _stepDescription;

        protected abstract string ExtractedTextContextKey { get; }
        protected abstract string ExtractedTextBlobNameContextKey { get; }
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            // Retrieve blob info from context
            var fileName = context.Get<string>("BlobFileName");
            var blobPath = context.Get<string>("BlobPath");
            var provider = context.Get<string>("ExtractionProvider") ?? "azure"; // e.g., "aws", "azure"

            if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(blobPath))
                throw new InvalidOperationException("BlobFileName or BlobPath is missing in WorkflowContext.");

            // 🧠 Dynamically resolve based on context/tenant/plan
            var extractionService = _strategyFactory.GetService(provider);

            var result = await extractionService.ExtractTextFromBlobAsync(blobPath, fileName);

            // ✅ Update Workflow Execution Log
            // TODO: Not sure why this is done here...For now, wrote in else condition in QProcessor
            /*await _workflowAuditService.UpdateWorkflowCompletionAsync(
                saaSTenantId: _saaSTenantId, 
                workflowExecutionPublicKey: _workflowExecutionId
                ,success:true, errorMessage: "", retries: 1);*/

            // 📤 Upload the extracted text to the same blob location as a `.txt` file
            var outputFileName = Path.GetFileNameWithoutExtension(fileName) + ".extracted.txt";
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(result.ExtractedText));
            await _blobStorageService.UploadFileAsync(blobPath, outputFileName, ms);

            // 🔁 Update context if needed for downstream commands
            /*context.Set("ExtractedText", result.ExtractedText);
            context.Set("ExtractedTextBlobName", $"{blobPath}/{outputFileName}".Replace("\\", "/"));*/

            var outputBlobName = $"{blobPath}/{fileName}.txt".Replace("\\", "/");

            context.Set(ExtractedTextContextKey, result.ExtractedText);
            context.Set(ExtractedTextBlobNameContextKey, outputBlobName);
        }
    }
}