using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Commands
{
    public class SplitPdfCommand : BaseCommand
    {
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IPdfService _pdfService;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public SplitPdfCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService,
            IPdfService pdfService, IAIExecutionContextAccessor aiContextAccessor)
            : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _blobStorageService = blobStorageService;
            _pdfService = pdfService;
        }
        public override string Name => nameof(SplitPdfCommand);

        public override string Description => "Split PDF into batches";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            var blobPath = context.Get<string>("BlobPath");
            var sourceFileName = context.Get<string>("BlobFileName");

            using var sourceFileStream =  await _blobStorageService.DownloadFileAsync(blobPath, sourceFileName);

            string destinationBlobPath = $"{blobPath}/splitfiles";

            // Detect page count
            int totalPages = await _pdfService.GetPageCountAsync(sourceFileStream);
            sourceFileStream.Position = 0;

            // If small PDF → extract normally
            if (totalPages <= 500)
            {
                //return await ExtractSinglePdfUsingIText(stream);
            }

            // Split into chunks of up to 500 pages
            var splitFiles = await _pdfService.SplitPdfUsingPdfSharpAsync(
                sourceFileStream,
                sourceFileName,
                destinationBlobPath,
                500);

            context.Set("splitFiles", splitFiles);
        }
    }
}
