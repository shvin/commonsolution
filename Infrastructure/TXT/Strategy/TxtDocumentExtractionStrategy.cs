using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.DocumentExtraction;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentExtractionResult = CS.Base.Domain.DocumentExtraction.DocumentExtractionResult;

namespace CS.Infra.TXT.Strategy
{
    public class TxtDocumentExtractionStrategy : IDocumentExtractionStrategy
    {
        private readonly ILogger<TxtDocumentExtractionStrategy> _logger;
        public TxtDocumentExtractionStrategy(ILogger<TxtDocumentExtractionStrategy> logger)
        {
            _logger = logger;
        }
        public async Task<DocumentExtractionResult> ExtractAsync(
            DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles, DocumentBatch file, int startPage)
        {
            if (meta == null)
                throw new ArgumentNullException(nameof(meta));

            //_logger.LogInformation("Starting TXT extraction for {FileName}", meta?.FileName);

            var result = new DocumentExtractionResult();

            // 1. Load stream asynchronously
            await using var stream = await meta.LoadStreamAsync();
            using var reader = new StreamReader(stream);
            
            var text = (await reader.ReadToEndAsync()).Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("TXT file {File} is empty.", meta.FileName);
                return result;
            }

            // Logical page number (TXT = single page)
            int pageNumber = startPage;

            // 1️⃣ Populate ExtractedPage (used for OCR-aware flows)
            result.Pages.Add(new ExtractedPage
            {
                PageNumber = pageNumber,
                Text = text,
                IsFromOCR = false
            });

            // 2️⃣ Populate DocumentPage (used by DOCX-style flows)
            result.DocumentPages.Add(new DocumentPage
            {
                PageNumber = pageNumber,
                Text = text
            });

            meta.TotalPages = 1;


            //_logger.LogInformation("Completed TXT extraction for {FileName}", meta?.FileName);

            return result;
        }
    }
}
