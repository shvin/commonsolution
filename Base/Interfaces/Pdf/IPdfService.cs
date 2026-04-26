using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.PDF;
using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Pdf
{
    public interface IPdfService
    {
        Task<PdfAnalysisResult> AnalyzePdfAsync(Stream pdfStream);
        PdfAnalysisResult AnalyzePdfFast(Stream pdfStream);
        Task<int> GetPageCountAsync(Stream pdfStream);
        Task<bool> ContainsImageAsync(Stream pdfStream);
        Task<string> ExtractImagesAsync(string pdfPath, string pdfName);
        IEnumerable<PageTextResult> ExtractTextByPageAsync(Stream pdfStream, int startPage);
        Task<bool> PageContainsImageAsync(Stream pdfStream, int pageNumber);
        Task<List<PageExtractionResult>> SplitPdfUsingPdfSharpAsync(
            Stream pdfStream,
            string sourceFileName, string destinationBlobPath,
            int batchSize = 500);
        IReadOnlyList<SplitPage> SplitToPagesAsync(byte[] pdfBytes, string stepName, WorkflowContext context);
    }
}
