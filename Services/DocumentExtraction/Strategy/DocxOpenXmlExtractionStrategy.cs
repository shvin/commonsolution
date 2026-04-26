using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.MicrosoftDocument;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using iText.Layout.Element;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentExtractionResult = CS.Base.Domain.DocumentExtraction.DocumentExtractionResult;
using Paragraph = DocumentFormat.OpenXml.Wordprocessing.Paragraph;

namespace CS.Services.DocumentExtraction.Strategy
{
    public class DocxOpenXmlExtractionStrategy : IDocxExtractionStrategy
    {
        private readonly ILogger<DocxOpenXmlExtractionStrategy> _logger;

        public DocxOpenXmlExtractionStrategy(
            ILogger<DocxOpenXmlExtractionStrategy> logger)
        {
            _logger = logger;
        }

        public async Task<DocumentExtractionResult> ExtractAsync(
            DocumentMetadata meta,
            IReadOnlyList<DocumentBatch> splitFiles,
            DocumentBatch file,
            int startPage)
        {
            using var stream = await meta.LoadStreamAsync();

            var result = new DocumentExtractionResult();

            using var doc = WordprocessingDocument.Open(stream, false);

            var body = doc.MainDocumentPart?.Document?.Body;

            if (body == null)
            {
                _logger.LogWarning("DOCX body empty.");
                return result;
            }

            int logicalPage = startPage;

            foreach (var paragraph in body.Elements<Paragraph>())
            {
                var text = paragraph.InnerText?.Trim();

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                result.DocumentPages.Add(new DocumentPage
                {
                    PageNumber = logicalPage++,
                    Text = text
                });
            }

            _logger.LogInformation(
                $"DOCX extraction completed. Pages={result.DocumentPages.Count}");

            return result;
        }
    }
}
