using CS.Base.Domain.PDF;
using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocumentAnalysis.Interfaces
{
    public interface IPdfAnalysisService
    {
        /// <summary>
        /// Runs a fast analysis of the PDF, counting pages and checking
        /// text-vs-empty distribution to determine whether OCR is required.
        /// </summary>
        Task<PdfAnalysisResult> AnalyzeFastAsync(Stream pdfStream, string fileName, string stepName, WorkflowContext context);

        /// <summary>
        /// Returns the total page count of the PDF.
        /// </summary>
        Task<int> GetPageCountAsync(Stream pdfStream);

        /// <summary>
        /// Determines whether OCR is likely required based on a PDF analysis result.
        /// </summary>
        bool NeedsOcr(PdfAnalysisResult analysis);

        /// <summary>
        /// Determines whether the PDF should be split into batches based on page count.
        /// </summary>
        bool ShouldSplit(int totalPages, int batchSize);
    }
}
