using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.PDF;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAnalysis;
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

namespace CS.Services.DocumentAnalysis.Commands
{
    public class AnalyzeGenericDocument : BaseCommand
    {
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IFileTypeDetector _fileTypeDetector;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        private readonly IDocumentAnalyzerFactory _documentAnalyzerFactory;
        public AnalyzeGenericDocument(
            string saaSTenantId, WorkflowTarget workflowTarget, string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService
            , IDocumentAnalyzerFactory documentAnalyzerFactory
            , IFileTypeDetector fileTypeDetector, IAIExecutionContextAccessor aiContextAccessor)
            : base(saaSTenantId, workflowTarget, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _blobStorageService = blobStorageService;
            _documentAnalyzerFactory = documentAnalyzerFactory;
            _fileTypeDetector = fileTypeDetector;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(AnalyzeGenericDocument);

        public override string Description => "Analyze any document.";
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
                var analyzer = _documentAnalyzerFactory.GetAnalyzer(documentType);

                var analysis = analyzer.Analyze(stream);

                // Store normalized values (independent of file type)
                context.Set("TotalUnits", analysis.TotalUnits);
                context.Set("TextUnits", analysis.TextUnits);
                context.Set("EmptyUnits", analysis.EmptyUnits);

                // OCR decision logic only applies to PDFs
                if (documentType == DocumentType.Pdf)
                {
                    var pctEmpty = analysis.EmptyUnits / (float)Math.Max(1, analysis.TotalUnits);

                    context.Set("PctEmptyTextPages", pctEmpty);

                    bool needsOcr = pctEmpty >= 0.50f;
                    context.Set("NeedsOcr", needsOcr);
                }
                else
                {
                    context.Set("NeedsOcr", false);
                }

                // Default batch size (can be overridden later)
                context.Set("BatchSize", 500);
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
