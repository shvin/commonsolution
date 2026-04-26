using CS.Base.Helpers.Streams.Interfaces;
using CS.Base.Helpers.Streams.Services;
using CS.Services.PDF.Helpers;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Xobject;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Infra.AzureStorage.Services;
using CS.Base.Domain.PDF;
using iText.Forms;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Extgstate;
using iText.Kernel.Pdf.Colorspace;
using CS.Base.Interfaces.Storage;
using CS.Base.Domain.DocumentExtraction;
using System.Text.RegularExpressions;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.Pdf;
using CS.Base.Domain.Workflow;
using DocumentFormat.OpenXml.Wordprocessing;

namespace CS.Services.PDF.Services
{
    public class PdfService: IPdfService
    {
        private readonly ISeekableStreamFactory _seekableStreamFactory;
        private readonly IStorageService _blobStorageService;

        public PdfService(IStorageService blobStorageService, ISeekableStreamFactory seekableStreamFactory)
        {
            _blobStorageService = blobStorageService;
            _seekableStreamFactory = seekableStreamFactory;
        }
        public async Task<PdfAnalysisResult> AnalyzePdfAsync(Stream pdfStream)
        {
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            return await StreamSafetyWrapper.WithSeekableStreamAsync(safeStream, async stream =>
            {
                using var pdfDoc = PdfStreamHelper.ReadPdfSafely(stream, out var reader);

                int totalPages = pdfDoc.GetNumberOfPages();
                int textPages = 0;
                int emptyTextPages = 0;
                int imagePages = 0;

                for (int pageNum = 1; pageNum <= totalPages; pageNum++)
                {
                    var page = pdfDoc.GetPage(pageNum);

                    // TEXT CHECK
                    var text = PdfTextExtractor.GetTextFromPage(page);
                    bool hasText = !string.IsNullOrWhiteSpace(text);

                    if (hasText) textPages++;
                    else emptyTextPages++;

                    // IMAGE CHECK (reuse your per-page logic)
                    if (await PageContainsImageAsync(stream, pageNum))
                        imagePages++;
                }

                return new PdfAnalysisResult
                {
                    TotalPages = totalPages,
                    TextPages = textPages,
                    EmptyTextPages = emptyTextPages/*,
                    ImagePages = imagePages*/
                };
            });
        }
        public PdfAnalysisResult AnalyzePdfFast(Stream pdfStream)
        {
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);
            using var pdfDoc = PdfStreamHelper.ReadPdfSafely(safeStream, out var reader);

            int total = pdfDoc.GetNumberOfPages();
            int textPages = 0;
            int emptyPages = 0;

            for (int pageNum = 1; pageNum <= total; pageNum++)
            {
                var page = pdfDoc.GetPage(pageNum);

                /*string text = PdfTextExtractor.GetTextFromPage(page, new SimpleTextExtractionStrategy());
                bool hasText = !string.IsNullOrWhiteSpace(text);*/

                if (PageHasTextFast(page))
                    textPages++;
                else
                    emptyPages++;
            }

            return new PdfAnalysisResult
            {
                TotalPages = total,
                TextPages = textPages,
                EmptyTextPages = emptyPages
            };
        }
        private bool PageHasTextFast_OLD(PdfPage page)
        {
            /*string text = PdfTextExtractor.GetTextFromPage(page, new SimpleTextExtractionStrategy());
            bool hasText = !string.IsNullOrWhiteSpace(text);

            // 14 secs COMPARED TO 3 secs using below code

            return hasText;*/

            // Read raw page content streams bytes (very fast)
            byte[] contentBytes = page.GetContentBytes();

            if (contentBytes == null || contentBytes.Length == 0)
                return false;

            // Look for text operators
            // BT ... ET = text block
            var content = Encoding.ASCII.GetString(contentBytes);

            if (content.Contains("BT") && content.Contains("ET"))
                return true;

            // Also detect direct text operators outside BT/ET
            if (content.Contains("Tj") || content.Contains("TJ"))
                return true;

            return false;
        }
        private bool PageHasTextFast_DIDNOTWORK(PdfPage page)
        {
            // Read raw page content stream (still the fastest approach)
            byte[] contentBytes = page.GetContentBytes();
            if (contentBytes == null || contentBytes.Length == 0)
                return false;

            // Decode as ASCII (safe for PDF operators)
            string content = Encoding.ASCII.GetString(contentBytes);

            // Quick reject: no BT or no ET = no text block at all
            if (!content.Contains("BT") || !content.Contains("ET"))
            {
                // fallback: check direct text operators (Tj/TJ)
                // but only if they include actual text in parentheses
                if (Regex.IsMatch(content, @"\([^\)]*\)\s*T[Jj]"))
                    return true;

                return false;
            }

            // Extract BT...ET blocks
            var matches = Regex.Matches(content, @"BT(.*?)ET", RegexOptions.Singleline);

            foreach (Match match in matches)
            {
                string inside = match.Groups[1].Value;

                // Detect real text: PDFs represent text as (something) within BT...ET
                // This ignores empty / whitespace OCR layers
                if (Regex.IsMatch(inside, @"\([^\)]+\)"))
                    return true;
            }

            return false;
        }
        private bool PageHasTextFast(PdfPage page)
        {
            // 1️⃣ Read raw content bytes
            var bytes = page.GetContentBytes();
            if (bytes == null || bytes.Length == 0)
                return false;

            // 2️⃣ Decode lightly (ASCII-safe)
            var content = Encoding.ASCII.GetString(bytes);

            // 3️⃣ Fast operator check
            if (content.Contains("BT") && content.Contains("ET"))
                return true;

            // 4️⃣ Fallback (only if needed): deep extraction
            // This runs only if operators might be missing (rare PDFs)
            var strategy = new SimpleTextExtractionStrategy();
            var processor = new PdfCanvasProcessor(strategy);
            // This automatically:
            // - Parses all content streams
            // - Decompresses them
            // - Recursively processes XObjects
            // - Extracts only actual text show operations
            processor.ProcessPageContent(page);

            return !string.IsNullOrWhiteSpace(strategy.GetResultantText());
        }
        private bool PageHasImages(PdfPage page)
        {
            var resources = page.GetResources();
            if (resources == null) return false;

            PdfDictionary xobjs = resources.GetResource(PdfName.XObject) as PdfDictionary;
            if (xobjs == null) return false;

            foreach (var entry in xobjs.EntrySet())
            {
                PdfObject obj = entry.Value;
                if (obj.IsIndirectReference()) obj = ((PdfIndirectReference)obj).GetRefersTo();

                if (obj is PdfStream stream)
                {
                    if (PdfName.Image.Equals(stream.GetAsName(PdfName.Subtype)))
                        return true;
                }
            }
            return false;
        }
        private bool PageHasSignificantImages(PdfPage page)
        {
            var resources = page.GetResources();
            if (resources == null) return false;

            PdfDictionary xobjs = resources.GetResource(PdfName.XObject) as PdfDictionary;
            if (xobjs == null) return false;

            foreach (var entry in xobjs.EntrySet())
            {
                PdfObject obj = entry.Value;
                if (obj.IsIndirectReference())
                    obj = ((PdfIndirectReference)obj).GetRefersTo();

                if (obj is PdfStream stream)
                {
                    if (!PdfName.Image.Equals(stream.GetAsName(PdfName.Subtype)))
                        continue;

                    // SAFELY get width/height (works even for JBIG2)
                    int? width = stream.GetAsInt(PdfName.Width);
                    int? height = stream.GetAsInt(PdfName.Height);

                    // Get image filter name
                    var filter = stream.GetAsName(PdfName.Filter);

                    // RULE 1: Full-page image → scanned page
                    var pageSize = page.GetPageSize();
                    float pageWidth = pageSize.GetWidth();
                    float pageHeight = pageSize.GetHeight();

                    float imgWidth = (float)width;
                    float imgHeight = (float)height;

                    if (Math.Abs(pageWidth - imgWidth) < 50f &&
                        Math.Abs(pageHeight - imgHeight) < 50f)
                    {
                        return true; // full-page scanned image
                    }

                    // RULE 2: Large images → significant content
                    if (width >= 600 && height >= 600)
                        return true;

                    // RULE 3: JBIG2 images are usually scanned content
                    if (PdfName.JBIG2Decode.Equals(filter))
                        return true;

                    // RULE 4: CCITT/Fax filters (old scanned pages)
                    if (PdfName.CCITTFaxDecode.Equals(filter))
                        return true;

                    // RULE 5: Ignore tiny logos, stamps, QR codes
                    if (width < 150 && height < 150)
                        continue;

                    // Otherwise treat as significant
                    return true;
                }
            }

            return false;
        }
        public async Task<int> GetPageCountAsync(Stream pdfStream)
        {
            // Ensure stream can be used multiple times
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            return await StreamSafetyWrapper.WithSeekableStreamAsync(safeStream, async stream =>
            {
                using var pdfDoc = PdfStreamHelper.ReadPdfSafely(stream, out var reader);

                // iText gives direct access to the page count
                int pageCount = pdfDoc.GetNumberOfPages();

                return pageCount;
            });
        }
        public async Task<bool> ContainsImageAsync(Stream pdfStream)
        {
            // ✅ Step 1: Ensure the stream is safe to reuse (factory)
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            // ✅ Step 2: Use functional wrapper to work with a safely seeked copy
            return await StreamSafetyWrapper.WithSeekableStreamAsync(safeStream, async stream =>
            {
                // ✅ Step 3: Load PDF safely (seekable + iText reader)
                using var pdfDoc = PdfStreamHelper.ReadPdfSafely(stream, out var reader);

                int totalObjects = pdfDoc.GetNumberOfPdfObjects();

                for (int i = 1; i <= totalObjects; i++)
                {
                    var obj = pdfDoc.GetPdfObject(i);
                    if (obj is PdfStream streamObj)
                    {
                        var subtype = streamObj.GetAsName(PdfName.Subtype);
                        if (PdfName.Image.Equals(subtype))
                        {
                            return true; // ✅ Found an image
                        }
                    }
                }

                return false; // ❌ No image stream found
            });
        }

        public async Task<string> ExtractImagesAsync(string pdfPath, string pdfName)
        {
            string json =
                await PdfImageTextExtractor.ExtractImagesAsJsonAsync(
                    pdfPath, pdfName, _blobStorageService);

            return json;
        }

        /* BEFORE factory
        public async Task<bool> ContainsImageAsync(Stream pdfStream)
        {
            // Ensure stream can be reused
            if (!pdfStream.CanSeek)
                throw new InvalidOperationException("Stream must be seekable");

            pdfStream.Seek(0, SeekOrigin.Begin);
            using var reader = new PdfReader(pdfStream);
            using var pdfDoc = new PdfDocument(reader);

            int objectCount = pdfDoc.GetNumberOfPdfObjects();

            for (int i = 1; i <= objectCount; i++)
            {
                var obj = pdfDoc.GetPdfObject(i);
                if (obj is PdfStream stream)
                {
                    var subtype = stream.GetAsName(PdfName.Subtype);
                    if (PdfName.Image.Equals(subtype))
                        return true;
                }
            }

            return false;
        }
        */
        /*public async Task<List<PageTextResult>> ExtractTextByPageAsync(Stream pdfStream, int startPage)
        {
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            return await StreamSafetyWrapper.WithSeekableStreamAsync(safeStream, async stream =>
            {
                using var pdfDoc = PdfStreamHelper.ReadPdfSafely(stream, out var reader);

                int pageCount = pdfDoc.GetNumberOfPages();
                var results = new List<PageTextResult>(pageCount);

                for (int i = 1; i <= pageCount; i++)
                {
                    var page = pdfDoc.GetPage(i);
                    var rawText = PdfTextExtractor.GetTextFromPage(page);

                    var cleanText = rawText?.Trim() ?? "";

                    int globalPage = startPage + (i - 1);

                    // Add a clear page header for LLM consumption
                    string header = $"📄 Page {globalPage}\n-----------------------\n";
                    string pageText = header + cleanText;

                    results.Add(new PageTextResult
                    {
                        PageNumber = globalPage,
                        Text = pageText?.Trim() ?? ""
                    });
                }

                //Console.WriteLine(results.ToTable(15));

                return results;
            });
        }*/
        // BELOW code is perf improvement of above
        public IEnumerable<PageTextResult> ExtractTextByPageAsync(Stream pdfStream, int startPage)
        {
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            using var pdfDoc = PdfStreamHelper.ReadPdfSafely(safeStream, out var reader);

            int pageCount = pdfDoc.GetNumberOfPages();

            for (int i = 1; i <= pageCount; i++)
            {
                var page = pdfDoc.GetPage(i);

                var strategy = new LocationTextExtractionStrategy();
                var rawText = PdfTextExtractor.GetTextFromPage(page, strategy);

                var cleanText = rawText?.Trim();
                if (string.IsNullOrWhiteSpace(cleanText))
                    continue;

                yield return new PageTextResult
                {
                    PageNumber = startPage + (i - 1),
                    Text = $"[PAGE_START:{startPage + (i - 1)}]\n" + cleanText + $"[PAGE_END:{startPage + (i - 1)}]\n" // no header
                };
            }
        }

        // BELOW code was written to avoid iText...but this took hours!
        /*public async Task<List<PageTextResult>> ExtractTextByPageAsync(Stream pdfStream, int startPage)
        {
            Console.WriteLine("using pdfpig");
            if (!pdfStream.CanSeek)
            {
                var ms = new MemoryStream();
                await pdfStream.CopyToAsync(ms);
                ms.Position = 0;
                pdfStream = ms;
            }
            else
            {
                pdfStream.Position = 0;
            }

            var results = new List<PageTextResult>();

            using var document = UglyToad.PdfPig.PdfDocument.Open(pdfStream);

            foreach (var page in document.GetPages())
            {
                var rawText = page.Text ?? "";
                var cleanText = rawText.Trim();

                int globalPage = startPage + (page.Number - 1);

                string header =
                    $"📄 Page {globalPage}\n-----------------------\n";

                results.Add(new PageTextResult
                {
                    PageNumber = globalPage,
                    Text = (header + cleanText).Trim()
                });
            }

            return results;
        }*/
        public async Task<bool> PageContainsImageAsync(Stream pdfStream, int pageNumber)
        {
            var safeStream = _seekableStreamFactory.EnsureSeekable(pdfStream);

            return await StreamSafetyWrapper.WithSeekableStreamAsync(safeStream, async stream =>
            {
                using var pdfDoc = PdfStreamHelper.ReadPdfSafely(stream, out var reader);

                var page = pdfDoc.GetPage(pageNumber);
                var resources = page.GetResources();

                // Access the raw underlying resources dictionary
                PdfDictionary resDict = resources.GetPdfObject();

                if (resDict == null)
                    return false;

                if (!resDict.ContainsKey(PdfName.XObject))
                    return false;

                PdfObject xobj = resDict.Get(PdfName.XObject);

                if (xobj is PdfDictionary xobjDict)
                {
                    foreach (var entry in xobjDict.EntrySet())
                    {
                        var obj = entry.Value;

                        // Resolve indirects
                        if (obj is PdfIndirectReference ir)
                            obj = ir.GetRefersTo();

                        if (obj is PdfStream streamObj)
                        {
                            var subtype = streamObj.GetAsName(PdfName.Subtype);

                            if (PdfName.Image.Equals(subtype))
                                return true;
                        }
                    }
                }

                return false;
            });
        }
        public async Task<List<PageExtractionResult>> SplitPdfIntoBatchesAsync(
            Stream pdfStream, string basePath, string originalFileName, 
            int batchSize = 500)
        {
            var results = new List<PageExtractionResult>();

            // 1️⃣ Read the entire PDF once
            byte[] pdfBytes;
            using (var ms = new MemoryStream())
            {
                await pdfStream.CopyToAsync(ms);
                pdfBytes = ms.ToArray();
            }

            // 2️⃣ Load page count from this byte array
            int totalPages;
            using (var ms = new MemoryStream(pdfBytes))
                totalPages = await GetPageCountAsync(ms);

            // 3️⃣ Loop splits
            for (int start = 1; start <= totalPages; start += batchSize)
            {
                int end = Math.Min(start + batchSize - 1, totalPages);
                string splitName = $"{Path.GetFileNameWithoutExtension(originalFileName)}_{start}-{end}.pdf";
                string fullBlobPath = $"{basePath}/splits/{splitName}";

                // 4️⃣ Fresh stream for each split = NO MORE PdfException
                using var splitStream = await ExtractPagesAsPdfStreamAsync(pdfBytes, start, end);

                splitStream.Position = 0;
                await _blobStorageService.UploadFileAsync($"{basePath}/splits", splitName, splitStream);

                results.Add(new PageExtractionResult
                {
                    StartPageNumber = start,
                    EndPageNumber = end,
                    FileName = splitName
                });
            }

            return results;
        }
        private async Task<MemoryStream> ExtractPagesAsPdfStreamAsync(byte[] pdfBytes, int startPage, int endPage)
        {
            // Create a fresh, isolated input stream for EACH split
            using var inputStream = new MemoryStream(pdfBytes);

            var output = new MemoryStream();

            using var reader = new PdfReader(inputStream);
            using var inputPdf = new PdfDocument(reader);

            using var writer = new PdfWriter(output);
            using var newPdf = new PdfDocument(writer);

            inputPdf.CopyPagesTo(startPage, endPage, newPdf);

            newPdf.Close();   // important

            output.Position = 0;
            return output;
        }
        public async Task<List<PageExtractionResult>> SplitPdfUsingPdfSharpAsync(
            Stream pdfStream,
            string sourceFileName, string destinationBlobPath, 
            int batchSize = 500)
        {
            var results = new List<PageExtractionResult>();

            // 1️⃣ Load original PDF into byte[]
            byte[] pdfBytes;
            using (var ms = new MemoryStream())
            {
                await pdfStream.CopyToAsync(ms);
                pdfBytes = ms.ToArray();
            }

            // 2️⃣ Open using PdfSharpCore (import mode)
            PdfSharpCore.Pdf.PdfDocument inputDoc;
            using (var inputMs = new MemoryStream(pdfBytes))
            {
                inputDoc = PdfSharpCore.Pdf.IO.PdfReader.Open(
                    inputMs,
                    PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Import
                );
            }

            int totalPages = inputDoc.PageCount;

            // 3️⃣ Split loop
            for (int start = 1; start <= totalPages; start += batchSize)
            {
                int end = Math.Min(start + batchSize - 1, totalPages);

                // Create output PDF
                var newDoc = new PdfSharpCore.Pdf.PdfDocument
                {
                    Version = inputDoc.Version
                };

                // Add pages safely
                for (int page = start - 1; page < end; page++)
                {
                    newDoc.Pages.Add(inputDoc.Pages[page]);
                }

                // Save output PDF to MemoryStream
                using var outMs = new MemoryStream();
                newDoc.Save(outMs, false);
                outMs.Position = 0;

                string splitFileName = $"{Path.GetFileNameWithoutExtension(sourceFileName)}_pages_{start}-{end}.pdf";

                // Upload to blob
                await _blobStorageService.UploadFileAsync($"{destinationBlobPath}", splitFileName, outMs);

                // Add metadata
                results.Add(new PageExtractionResult
                {
                    StartPageNumber = start,
                    EndPageNumber = end,
                    FileName = splitFileName,
                    RawMarkdown = "",
                    RawText = "",
                    Items = new()
                });
            }

            return results;
        }
        public IReadOnlyList<SplitPage> SplitToPagesAsync(byte[] pdfBytes, string stepName, WorkflowContext context)
        {
            var pages = new List<SplitPage>();

            using (var ms = new MemoryStream(pdfBytes))
            {
                var doc = PdfSharpCore.Pdf.IO.PdfReader.Open(
                    ms,
                    PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Import
                );

                for (int i = 0; i < doc.PageCount; i++)
                {
                    using var outMs = new MemoryStream();

                    var newDoc = new PdfSharpCore.Pdf.PdfDocument();
                    newDoc.Version = doc.Version;

                    newDoc.Pages.Add(doc.Pages[i]);

                    newDoc.Save(outMs, false);

                    pages.Add(new SplitPage
                    {
                        PageNumber = i + 1,
                        Bytes = outMs.ToArray()
                    });
                }
            }

            return pages;
        }
    }
    public static class PageTextResultExtensions
    {
        public static string ToTable(this IEnumerable<PageTextResult> pages, int textPreviewLength = 15)
        {
            if (pages == null || !pages.Any())
                return "No extracted page results.";

            const int col1 = 12;  // PageNumber
            int col2 = textPreviewLength + 3; // preview + "..."

            var sb = new System.Text.StringBuilder();

            // Header Row
            sb.AppendLine(
                $"{"PageNumber".PadRight(col1)}" +
                $"{"TextPreview".PadRight(col2)}"
            );

            sb.AppendLine(new string('-', col1 + col2));

            // Rows
            foreach (var p in pages.OrderBy(x => x.PageNumber))
            {
                string cleanPreview = ExtractPreview(p.Text, textPreviewLength);

                sb.AppendLine(
                    $"{p.PageNumber.ToString().PadRight(col1)}" +
                    $"{cleanPreview.PadRight(col2)}"
                );
            }

            return sb.ToString();
        }

        private static string ExtractPreview(string text, int length)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // Remove your LLM header prefix:
            // "📄 Page X\n-----------------------\n"
            var lines = text.Split('\n');
            string firstContentLine = lines.Length > 2 ? string.Join(" ", lines.Skip(2)) : text;

            // Trim whitespace
            firstContentLine = firstContentLine.Trim();

            // Limit to preview length
            return firstContentLine.Length <= length
                ? firstContentLine
                : firstContentLine.Substring(0, length) + "...";
        }
    }
}
