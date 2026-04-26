using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.Pdf;
using CS.Infra.AzureDocIntel;
using CS.Infra.MicrosoftDocument.Strategy;
using CS.Infra.TXT.Strategy;
using CS.Services.PDF.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Strategy
{
    public class ExtractionStrategyFactory : IExtractionStrategyFactory
    {
        private readonly IPdfService _pdfService;
        private readonly ADIWrapper _aDIWrapper;
        private readonly ITextExtractionStrategy _itextStrategy;
        private readonly AzureDocumentIntelExtractionStrategy _azureStrategy;
        private readonly DocxOpenXmlExtractionStrategy _docxStrategy;
        private readonly TxtDocumentExtractionStrategy _txtStrategy;
        //private readonly HybridExtractionStrategy _hybridStrategy;

        //private readonly IDocxInspector _docxInspector; // Optional
        private readonly ILogger<ExtractionStrategyFactory> _logger;

        public ExtractionStrategyFactory(
            IPdfService pdfService,
            ADIWrapper aDIWrapper,
            ITextExtractionStrategy itextStrategy,
            AzureDocumentIntelExtractionStrategy azureStrategy,
            //HybridExtractionStrategy hybridStrategy,
            //IDocxInspector docxInspector,
            TxtDocumentExtractionStrategy txtStrategy
            , ILogger<ExtractionStrategyFactory> logger)
        {
            _pdfService = pdfService;
            _aDIWrapper = aDIWrapper;
            _itextStrategy = itextStrategy; 
            _azureStrategy = azureStrategy;
            //_hybridStrategy = hybridStrategy;
            //_docxInspector = docxInspector;
            _txtStrategy = txtStrategy;
            _logger = logger;
        }

        public async Task<IDocumentExtractionStrategy> ResolveAsync(DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles)
        {
            // -------------------------------------------------------
            // 1. Provider override (user/workflow explicitly forced)
            // -------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(meta.Provider))
            {
                switch (meta.Provider.ToLowerInvariant())
                {
                    case "itext": return _itextStrategy;
                    case "azure": return _azureStrategy;
                    case "docx": return _docxStrategy;
                    case "txt": return _txtStrategy;
                    //case "hybrid": return _hybridStrategy;
                    //case "openxml": return _itextStrategy; // DOCX extractor, if added later
                }
            }

            // -------------------------------------------------------
            // 2. Detect DOCX / Word documents
            // -------------------------------------------------------
            /*if (meta.IsDocx)
            {
                _logger.LogInformation("DOCX document detected.");

                var docxInfo = await _docxInspector.AnalyzeAsync(meta);
                if (docxInfo.ContainsImages)
                {
                    _logger.LogInformation("DOCX contains images — converting to PDF + Azure DI");
                    return _azureStrategy;
                }

                _logger.LogInformation("DOCX is text-dominant — using OpenXML strategy");
                return _itextStrategy; // Replace with DocxOpenXmlExtractionStrategy when added
            }*/
            if (meta.IsDocx)
            {
                _logger.LogInformation("DOCX detected — using OpenXML strategy.");
                return _docxStrategy;
            }

            if (meta.IsTxt)
            {
                _logger.LogInformation("TXT detected — using Txt strategy.");
                return _txtStrategy;
            }

            // -------------------------------------------------------
            // 3. Detect PDFs
            // -------------------------------------------------------
            if (meta.IsPdf)
            {
                //return _azureStrategy;
                _logger.LogInformation("PDF detected — SmartClassifier engaged.");

                using var pdfStream = await meta.LoadStreamAsync();

                var stopwatch = new Stopwatch();

                stopwatch.Start();
                var analysis = _pdfService.AnalyzePdfFast(pdfStream);
                stopwatch.Stop();
                
                double seconds = stopwatch.Elapsed.TotalSeconds;

                float pctEmpty = analysis.PctEmptyTextPages;

                _logger.LogInformation(
                    $"PDF Analysis in {seconds:N2} sec: Total={analysis.TotalPages}, Text={analysis.TextPages}, " +
                    $"Empty={analysis.EmptyTextPages}, " +
                    $"PctEmpty={analysis.PctEmptyTextPages:P}"
                );

                // RULE 1 — True scanned PDF (majority pages have no text)
                if (analysis.PctEmptyTextPages >= 0.50f)    // 50%+
                {
                    _logger.LogInformation("SCANNED → OCR required (Azure DI)");
                    return _azureStrategy;
                }

                // RULE 2 — Text-native (most text present)
                if (analysis.PctEmptyTextPages <= 0.05f)   // 95% of pages have text
                {
                    _logger.LogInformation("TEXT-NATIVE → iText extraction");
                    return _itextStrategy;
                }

                // RULE 3 — Mixed-content section (some scans + some text)
                _logger.LogInformation("MIXED → Hybrid strategy");
                return _azureStrategy; //_hybridStrategy;

                // DEFAULT — Safe bet = iText
                _logger.LogInformation("Default → Text-dominant → iText Strategy.");
                return _itextStrategy;
            }

            // -------------------------------------------------------
            // 4. Images: PNG / JPG / TIFF
            // -------------------------------------------------------
            if (meta.IsImage)
            {
                _logger.LogInformation("Image file detected — using Azure DI OCR.");
                return _azureStrategy;
            }

            // -------------------------------------------------------
            // 5. Fallback
            // -------------------------------------------------------
            _logger.LogWarning("Unknown file type — defaulting to Azure DI.");
            return _azureStrategy;
        }
    }
}
