using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.PDF;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentIndexing;
using CS.Services.PDF.Services;
using DocumentAnalysis.Interfaces;
using DocumentAnalysis.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Commands
{
    public class DocumentAnalysisCommand : BaseCommand
    {
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IPdfAnalysisService _pdfAnalysisService;
        private readonly IFileTypeDetector _fileTypeDetector;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public DocumentAnalysisCommand(
            string saaSTenantId, WorkflowTarget workflowTarget, string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService,
            IPdfAnalysisService pdfAnalysisService,
            IFileTypeDetector fileTypeDetector, IAIExecutionContextAccessor aiContextAccessor)
            : base(saaSTenantId, workflowTarget, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _blobStorageService = blobStorageService;
            _pdfAnalysisService = pdfAnalysisService;
            _fileTypeDetector = fileTypeDetector;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(DocumentAnalysisCommand);

        public override string Description => "Analyze document.";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                //throw new Exception("TEST Exception: Document Analysis");
                var blobPath = context.Get<string>("BlobPath");
                var fileName = context.Get<string>("BlobFileName");

                await context.Logger.LogAsync(
                    context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "", 
                    $"{fileName}: Starting analysis");

                // Load the file stream
                using var stream = await _blobStorageService.DownloadFileAsync(blobPath, fileName);

                // Detect document type (PDF, DOCX, Image, etc.)
                DocumentType documentType = _fileTypeDetector.Detect(fileName);
                context.Set("DocumentType", documentType);

                await context.Logger.LogAsync(
                    context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "", 
                    $"{fileName}: Document type is {documentType}");

                // Only PDFs require deeper analysis (page count, OCR heuristic, text content, etc.)
                if (documentType == DocumentType.Pdf)
                {
                    PdfAnalysisResult analysis = await _pdfAnalysisService.AnalyzeFastAsync(stream, fileName, Name, context);

                    context.Set("TotalPages", analysis.TotalPages);
                    context.Set("TextPages", analysis.TextPages);
                    context.Set("EmptyPages", analysis.EmptyTextPages);
                    context.Set("PctEmptyTextPages", analysis.PctEmptyTextPages);

                    // Determine if PDF needs OCR
                    bool needsOcr = analysis.PctEmptyTextPages >= 0.50f;
                    context.Set("NeedsOcr", needsOcr);

                    // Default batch size for splitting (configurable later)
                    context.Set("BatchSize", 500);
                }
                else
                {
                    //AnalyzeNonPdf(context, documentType);
                }
            }
            catch (Exception ex)
            {
                throw new DocumentAnalysisFailedException(
                    "Unexpected error while analyzing document",
                    ex);
            }

        }
    }
}
