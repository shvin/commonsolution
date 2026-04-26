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
/*using CS.Infra.OpenAI.Exceptions;
using CS.Infra.OpenAI.Interfaces;*/
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Commands
{
    public class AzureDocumentExtractionCommand : BaseCommand
    {
        private readonly IDocumentExtractionService _docExtractionService;
        private readonly IDocumentExtractionStrategyFactory _strategyFactory;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly string _stepDescription;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        /*private readonly IOpenAIEmbeddingClient _openAIEmbeddingClient;*/
        /*private readonly IOpenAIClassificationClient _openAIClassificationClient;*/

        public AzureDocumentExtractionCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, string stepDescription,
            IDocumentExtractionStrategyFactory strategyFactory
            //,IDocumentExtractionService docExtractionService
            , IWorkflowAuditService workflowAuditService
            , IAIExecutionContextAccessor aiContextAccessor
            /*, IOpenAIEmbeddingClient openAIEmbeddingClient*/
            /*, IOpenAIClassificationClient openAIClassificationClient*/
            , IStorageService blobStorageService)
        : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            //_docExtractionService = docExtractionService;
            _strategyFactory = strategyFactory;
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _stepDescription = stepDescription;
            _blobStorageService = blobStorageService;
            _aiContextAccessor = aiContextAccessor;
            /*_openAIEmbeddingClient = openAIEmbeddingClient;*/
            /*_openAIClassificationClient = openAIClassificationClient;*/
        }

        public override string Name => nameof(AzureDocumentExtractionCommand);

        public override string Description => _stepDescription;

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
            await _workflowAuditService.UpdateWorkflowCompletionAsync(
                saaSTenantId: _saaSTenantId, 
                workflowExecutionPublicKey: _workflowExecutionId
                ,success:true, errorMessage: "", retries: 1);

            // 📤 Upload the extracted text to the same blob location as a `.txt` file
            var outputFileName = Path.GetFileNameWithoutExtension(fileName) + ".extracted.txt";
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(result.ExtractedText));
            await _blobStorageService.UploadFileAsync(blobPath, outputFileName, ms);

            var pageSummaries = new List<string>();

            foreach (var page in result.Pages)
            {
                pageSummaries.Add($"📄 Page {page.PageNumber}:\n{page.Text.Trim()}");
            }

            var outputFileNameWithPages = Path.GetFileNameWithoutExtension(fileName) + ".extractedPages.txt";
            string logContent = string.Join("\n\n", pageSummaries);
            using var ms1 = new MemoryStream(Encoding.UTF8.GetBytes(logContent));
            await _blobStorageService.UploadFileAsync(blobPath, outputFileNameWithPages, ms1);

            // 🔁 Update context if needed for downstream commands
            /*context.Set("DocumentClassificationResult", documentClassificationResult);*/
            context.Set("ExtractedPages", result.Pages);
            context.Set("ExtractedText", result.ExtractedText);
            context.Set("ExtractedTextBlobName", $"{blobPath}/{outputFileName}".Replace("\\", "/"));
        }
    }
}