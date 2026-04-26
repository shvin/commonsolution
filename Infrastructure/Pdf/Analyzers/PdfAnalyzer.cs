using CS.Base.Domain.DocumentAnalysis;
using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Domain.PDF;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Base.Interfaces.Pdf;
using CS.Infra.Pdf.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.Pdf.Analyzers
{
    public class PdfAnalyzer : IDocumentAnalyzer
    {
        private static IPdfService _pdfService;
        public PdfAnalyzer(IPdfService pdfService)
        {
            _pdfService = pdfService;
        }
        public bool CanHandle(DocumentType documentType)
        => documentType == DocumentType.Pdf;

        public DocumentAnalysisResult Analyze(Stream stream)
        {
            PdfAnalysisResult pdfAnalysisResult = _pdfService.AnalyzePdfFast(stream);

            return new DocxAnalysisResult
            {
                TotalBlocks = pdfAnalysisResult.TotalPages,
                TextBlocks = pdfAnalysisResult.TextPages,
                EmptyBlocks = pdfAnalysisResult.EmptyTextPages
            };
        }
    }
}
