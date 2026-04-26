using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.MicrosoftDocument;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DocumentExtractionResult = CS.Base.Domain.DocumentExtraction.DocumentExtractionResult;
using Paragraph = DocumentFormat.OpenXml.Wordprocessing.Paragraph;

namespace CS.Infra.MicrosoftDocument.Strategy
{
    public class DocxOpenXmlExtractionStrategy : IDocxExtractionStrategy
    {
        private const int MaxPageLengthChars = 1200;
        private const int HeadingAllCapsThreshold = 60;

        private readonly ILogger<DocxOpenXmlExtractionStrategy> _logger;

        public DocxOpenXmlExtractionStrategy(
            ILogger<DocxOpenXmlExtractionStrategy> logger)
        {
            _logger = logger;
        }

        public async Task<DocumentExtractionResult> ExtractAsync(DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles, DocumentBatch file, int startPage)
        {
            // 1. Load stream asynchronously
            using var stream = await meta.LoadStreamAsync();

            // 2. Open Document
            // Note: We use 'using' to ensure the package is closed explicitly
            using var doc = WordprocessingDocument.Open(stream, false);
            var body = doc.MainDocumentPart?.Document?.Body;

            var result = new DocumentExtractionResult();

            if (body == null)
            {
                _logger.LogWarning("DOCX body was empty or MainDocumentPart is missing.");
                return result;
            }

            var buffer = new StringBuilder();
            int logicalPage = startPage;

            // 3. Iterate ALL block-level elements (Paragraphs AND Tables)
            foreach (var element in body.Elements())
            {
                // Extract text based on element type
                string? rawText = element switch
                {
                    Paragraph p => ExtractTextFromParagraph(p),
                    Table t => ExtractTextFromTable(t),
                    _ => null // Ignore unsupported elements (SectionProperties, etc)
                };

                if (string.IsNullOrWhiteSpace(rawText)) continue;

                var text = CleanDocxText(rawText);
                if (string.IsNullOrWhiteSpace(text)) continue;

                // Check against Artifact Regex
                if (ArtifactLoopRegex.IsMatch(text)) continue;

                // Determine if this starts a new logical section
                // (Only paragraphs act as headings, tables usually don't)
                bool isHeading = element is Paragraph pCheck && IsHeading(pCheck, text);

                // Flush buffer if we hit a heading OR the buffer is too full
                if ((isHeading && buffer.Length > 0) || buffer.Length > MaxPageLengthChars)
                {
                    AddPage(result, buffer, ref logicalPage);
                    // buffer is cleared inside AddPage to prevent allocation issues
                }

                buffer.AppendLine(text);
            }

            // Flush remaining content
            if (buffer.Length > 0)
            {
                AddPage(result, buffer, ref logicalPage);
            }

            _logger.LogInformation("DOCX extraction completed. LogicalPages={Count}", result.DocumentPages.Count);

            return result;
        }
        /// <summary>
        /// extracts text from a paragraph, respecting tabs and breaks.
        /// Replaces InnerText to prevent "HelloWorld" merging issues.
        /// </summary>
        private static string ExtractTextFromParagraph(Paragraph p)
        {
            var sb = new StringBuilder();
            foreach (var run in p.Descendants<Run>())
            {
                // Handle Tabs
                if (run.Descendants<TabChar>().Any()) sb.Append('\t');

                // Handle Breaks
                if (run.Descendants<Break>().Any()) sb.Append(' ');

                // Handle Text
                foreach (var t in run.Descendants<Text>())
                {
                    sb.Append(t.Text);
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Recursively extracts text from tables (Rows -> Cells -> Paragraphs)
        /// </summary>
        private static string ExtractTextFromTable(Table table)
        {
            var sb = new StringBuilder();

            foreach (var row in table.Elements<TableRow>())
            {
                foreach (var cell in row.Elements<TableCell>())
                {
                    // A cell contains paragraphs
                    foreach (var p in cell.Elements<Paragraph>())
                    {
                        sb.Append(ExtractTextFromParagraph(p));
                        sb.Append(' '); // Space between cell contents
                    }
                    //sb.Append(" | "); // Visual separator for columns (optional)
                    sb.Append("; "); // LLMs interpret semicolons more naturally than pipes.
                }
                sb.AppendLine(); // New line for rows
            }
            return sb.ToString();
        }

        private static bool IsHeading(Paragraph paragraph, string text)
        {
            // 1. Check Style ID
            var styleId = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;

            if (!string.IsNullOrEmpty(styleId) &&
                styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // 2. Check "Fake" Visual Headings (Short & ALL CAPS)
            // Using ordinal comparison is faster than creating a new ToUpper string
            if (text.Length > 0 &&
                text.Length < HeadingAllCapsThreshold &&
                IsAllUpper(text))
            {
                return true;
            }

            return false;
        }

        // Allocation-free Check for UpperCase
        private static bool IsAllUpper(string input)
        {
            foreach (char c in input)
            {
                if (char.IsLetter(c) && !char.IsUpper(c))
                    return false;
            }
            return true;
        }

        private static void AddPage(
            DocumentExtractionResult result,
            StringBuilder buffer,
            ref int logicalPage)
        {
            if (buffer.Length == 0) return;

            result.DocumentPages.Add(new DocumentPage
            {
                PageNumber = logicalPage++,
                Text = buffer.ToString().Trim()
            });

            buffer.Clear();
        }

        private static string CleanDocxText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            // Don't trim immediately, Regex might rely on boundaries, 
            // though your specific regexes seem okay with trimmed input.
            text = text.Trim();

            // 1. Remove leading layout artifacts
            text = LeadingArtifactRegex.Replace(text, "");

            // 2. Remove numeric artifacts stuck before words
            text = ArtifactBeforeTextRegex.Replace(text, "");

            // 3. Normalize whitespace
            text = MultiSpaceRegex.Replace(text, " ");

            return text.Trim();
        }

        // Compiled Regex for the "skip obvious artifacts" logic inside the loop
        private static readonly Regex ArtifactLoopRegex = new(@"^-?\d{8,}$", RegexOptions.Compiled | RegexOptions.Singleline);

        // Existing Regexes (Optimized)
        private static readonly Regex LeadingArtifactRegex = new(@"^\-?\d{5,}(-\d{3,})*", RegexOptions.Compiled);

        private static readonly Regex ArtifactBeforeTextRegex = new(@"\b\-?\d{5,}(-\d{3,})*(?=[A-Z])", RegexOptions.Compiled);

        private static readonly Regex MultiSpaceRegex = new(@"\s{2,}", RegexOptions.Compiled);
    }
}
