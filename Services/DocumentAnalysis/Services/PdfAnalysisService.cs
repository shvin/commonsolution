using CS.Base.Domain.PDF;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Pdf;
using CS.Services.PDF.Services;
using DocumentAnalysis.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocumentAnalysis.Services
{
    public class PdfAnalysisService : IPdfAnalysisService
    {
        private readonly IPdfService _pdfService;
        private readonly ILogger<PdfAnalysisService> _logger;

        public PdfAnalysisService(
            IPdfService pdfService,
            ILogger<PdfAnalysisService> logger)
        {
            _pdfService = pdfService;
            _logger = logger;
        }

        /// <summary>
        /// Runs a fast analysis on the PDF using PdfService.AnalyzePdfFast.
        /// </summary>
        public async Task<PdfAnalysisResult> AnalyzeFastAsync(Stream pdfStream, string fileName, string stepName, WorkflowContext context)
        {
            try
            {
                pdfStream.Position = 0;

                await context.Logger.LogAsync(
                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                    $"{fileName} Analyzing PDF");

                var stopwatch = new Stopwatch();

                stopwatch.Start();

                var analysis = _pdfService.AnalyzePdfFast(pdfStream);

                stopwatch.Stop();

                double seconds = stopwatch.Elapsed.TotalSeconds;

                await context.Logger.LogAsync(
                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                    $"{fileName} Analyzed in {seconds:N2} sec: Pages Summary: Total={analysis.TotalPages}, Primarily Text={analysis.TextPages}, " +
                    $"Empty = {analysis.EmptyTextPages}, " +
                    $"% Empty={analysis.PctEmptyTextPages:P}");

                return analysis;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to analyze PDF: {File}", fileName);
                throw;
            }
        }

        /// <summary>
        /// Returns total pages for the PDF.
        /// </summary>
        public async Task<int> GetPageCountAsync(Stream pdfStream)
        {
            pdfStream.Position = 0;

            //var analysis = await _pdfService.AnalyzePdfFast(pdfStream);
            return 0/*analysis.TotalPages*/;
        }

        /// <summary>
        /// Determines whether OCR is required based on the PDF analysis result.
        /// Uses the heuristic: if >= 50% pages are empty of text, treat as scanned.
        /// </summary>
        public bool NeedsOcr(PdfAnalysisResult analysis)
        {
            if (analysis is null)
                return true;

            return analysis.PctEmptyTextPages >= 0.50f;
        }

        /// <summary>
        /// Determines whether the PDF should be split into batches 
        /// based on page count and batch size.
        /// </summary>
        public bool ShouldSplit(int totalPages, int batchSize)
        {
            if (totalPages <= 0 || batchSize <= 0)
                return false;

            return totalPages > batchSize;
        }
    }
}
