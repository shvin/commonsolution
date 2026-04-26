using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentPreProcessing;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocumentPreProcessing.Services
{
    public class DocumentSplitter : IDocumentSplitter
    {
        private readonly IPdfSplitter _pdfSplitter;
        private readonly ILogger<DocumentSplitter> _logger;

        public DocumentSplitter(
            IPdfSplitter pdfSplitter,
            ILogger<DocumentSplitter> logger)
        {
            _pdfSplitter = pdfSplitter;
            _logger = logger;
        }

        public async Task<IReadOnlyList<DocumentBatch>> SplitAsync(
            string documentPublicId,
            string saaSTenantId,
            byte[] fileBytes,
            DocumentType documentType,
            string originalFileName,
            string originalFilePath,
            int batchSize,
            string stepName,
            WorkflowContext context)
        {
            await context.Logger.LogAsync(
                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                    $"{originalFileName}: Determining splitter");

            return documentType switch
            {
                DocumentType.Pdf =>
                    await _pdfSplitter.SplitPdfAsync(documentPublicId, saaSTenantId, fileBytes, originalFileName, originalFilePath, batchSize, stepName, context),

                DocumentType.Word =>
                    throw new NotImplementedException("Word splitting not implemented yet"),

                DocumentType.Image =>
                    throw new NotImplementedException("Image/TIFF splitting not implemented yet"),

                _ =>
                    throw new InvalidOperationException($"Unsupported document type: {documentType}")
            };
        }
    }
}
