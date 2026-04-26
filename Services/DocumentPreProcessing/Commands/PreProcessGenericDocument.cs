using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentPreProcessing.Commands
{
    public class PreProcessGenericDocument : BaseCommand
    {
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IDocumentSplitter _documentSplitter;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        private readonly IDocumentPreProcessorFactory _documentPreProcessorFactory;
        public PreProcessGenericDocument(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService,
            IDocumentSplitter documentSplitter, IAIExecutionContextAccessor aiContextAccessor, IDocumentPreProcessorFactory documentPreProcessorFactory)
            : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _saaSTenantId = saaSTenantId;
            _documentSplitter = documentSplitter;
            _blobStorageService = blobStorageService;
            _aiContextAccessor = aiContextAccessor;
            _documentPreProcessorFactory = documentPreProcessorFactory;
        }
        public override string Name => nameof(PreProcessGenericDocument);

        public override string Description => "PreProces document, e.g. split etc.";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                // -----------------------------------------------------------
                // 1. Load metadata from workflow context
                // -----------------------------------------------------------
                string documentPublicId = _aiContextAccessor.Current.EntityPublicId; // context.Get<string>("DocumentPublicId");
                string blobPath = context.Get<string>("BlobPath");
                string fileName = context.Get<string>("BlobFileName");

                DocumentType docType = context.Get<DocumentType>("DocumentType");
                int totalPages = context.Get<int>("TotalPages");
                bool shouldSplit = context.Get<bool>("ShouldSplit");
                int batchSize = context.Get<int>("BatchSize");

                // -----------------------------------------------------------
                // 1: Download the large PDF into memory (stream)
                // -----------------------------------------------------------

                await context.Logger.LogAsync(
                        context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                        $"{fileName}: Fetching from storage");

                var fileBytes = await _blobStorageService.DownloadFileBytesAsync(blobPath, fileName);

                var processor = _documentPreProcessorFactory.Get(docType);

                IReadOnlyList<DocumentBatch> splitFiles = await processor.ProcessAsync(
                    new DocumentPreProcessingRequest
                    {
                        SaaSTenantId = _saaSTenantId,
                        DocumentPublicId = documentPublicId,
                        FileBytes = fileBytes,
                        FileName = fileName,
                        BlobPath = blobPath,
                        BatchSize = batchSize,
                        Context = context
                    });

                /*// -----------------------------------------------------------
                // 2. Set output folder for splits
                // -----------------------------------------------------------
                string splitFolder = "splits";

                // -----------------------------------------------------------
                // 3. Perform splitting using IDocumentSplitter
                // -----------------------------------------------------------

                await context.Logger.LogAsync(
                        context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                        $"{fileName}: Splitting file");

                IReadOnlyList<DocumentBatch> splitFiles = await _documentSplitter.SplitAsync(
                    documentPublicId, _saaSTenantId, pdfBytes, docType, fileName, blobPath, batchSize, Name, context);

                await context.Logger.LogAsync(
                        context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                        $"{fileName}: Splitting successfull");*/

                // -----------------------------------------------------------
                // 4. Persist split metadata back into workflow context
                // -----------------------------------------------------------
                context.Set("SplitFiles", splitFiles);
                context.Set("NumberOfBatches", splitFiles.Count);
                context.Set("IsSplit", true);
            }
            catch (Exception ex)
            {
                throw new DocumentPreProcessingFailedException(
                    "Unexpected error while pre-processing document",
                    ex); 
            }
        }
    }
}
