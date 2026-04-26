using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.Pdf;
using CS.Services.PDF.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using DocumentExtractionResult = CS.Base.Domain.DocumentExtraction.DocumentExtractionResult;

namespace CS.Services.DocumentExtraction.Strategy
{
    public class ITextExtractionStrategy : IDocumentExtractionStrategy
    {
        private readonly IPdfService _pdfService;

        public ITextExtractionStrategy(IPdfService pdfService)
        {
            _pdfService = pdfService;
        }

        public async Task<DocumentExtractionResult> ExtractAsync(
            DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles, DocumentBatch file, int startPage)
        {
            //Console.WriteLine($"Extracting {file.FileName}");

            // Load stream from blob, using the BlobLoader callback
            using var stream = await meta.LoadStreamAsync();

            //Console.WriteLine($"Loaded: {stream.Length} bytes");

            // 1️⃣ Extract text per page
            var pageTexts = _pdfService.ExtractTextByPageAsync(stream, startPage);

            var pages = new List<(string Text, int PageNumber)>();

            // 2️⃣ Reset stream for image analysis
            stream.Position = 0;

            // Prepare result container
            var result = new DocumentExtractionResult();

            // 3️⃣ Loop through each page
            int index = 0;
            foreach (var page in pageTexts)
            {
                index++;

                result.DocumentPages.Add(new DocumentPage
                {
                    PageNumber = page.PageNumber,
                    Text = page.Text
                });

                pages.Add((page.Text, page.PageNumber));
            }
            //Console.WriteLine($"Created {pages.Count} pages");
            return result;
        }
    }
}
