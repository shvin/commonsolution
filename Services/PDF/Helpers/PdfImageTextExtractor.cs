using System.IO;
using System.Linq;
using System.Text.Json;
using CS.Base.Interfaces.Storage;
using CS.Infra.AzureStorage.Services;
using CS.Services.iText.Models;
using CS.Services.PDF.Listeners;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Xobject;

namespace CS.Services.PDF.Helpers
{
    public static class PdfImageTextExtractor
    {
        public class PdfImageResult
        {
            public int PageNumber { get; set; }
            public List<ImageInfo> Images { get; set; } = new();
        }

        public class ImageInfo
        {
            public string ImageName { get; set; }
            public string Bounds { get; set; }
            public string Text { get; set; }
        }

        public class PositionedImage
        {
            public int Index { get; set; }
            public byte[] ImageBytes { get; set; }
            public Rectangle Bounds { get; set; }
        }

        public class PositionedTextBlock
        {
            public int PageNumber { get; set; }
            public string Text { get; set; }
            public Rectangle Bounds { get; set; }
        }

        public class ImageTextAssociation
        {
            public int ImageIndex { get; set; }
            public string TextLabel { get; set; }
            public string OutputImagePath { get; set; }
        }

        public class TextLocationExtractionStrategy : IEventListener
        {
            private readonly int _pageNumber;
            public List<PositionedTextBlock> TextBlocks { get; } = new();

            public TextLocationExtractionStrategy(int pageNumber) => _pageNumber = pageNumber;

            public void EventOccurred(IEventData data, EventType type)
            {
                if (type != EventType.RENDER_TEXT) return;
                var renderInfo = (TextRenderInfo)data;
                var bounds = renderInfo.GetBaseline().GetBoundingRectangle();

                TextBlocks.Add(new PositionedTextBlock
                {
                    PageNumber = _pageNumber,
                    Text = renderInfo.GetText(),
                    Bounds = bounds
                });
            }

            public ICollection<EventType> GetSupportedEvents() => null;
        }

        public static async Task<string> ExtractImagesAsJsonAsync(string pdfPath, string pdfName, IStorageService blobStorageService)
        {
            Stream pdfStream = await blobStorageService.DownloadFileAsync(pdfPath, pdfName);

            using var reader = new PdfReader(pdfStream);
            /*using var pdfDoc = new PdfDocument(new PdfReader(pdfPath));*/
            using var pdfDoc = new PdfDocument(reader);

            /*Directory.CreateDirectory(outputDir);*/

            //var images = ExtractAllImages(pdfDoc);
            var images = new List<PositionedImage>();

            List<PdfImageResult> results = new();
            List<ImageWithText> allMatches = new();
            int imageCounter = 1;

            for (int pageNum = 1; pageNum <= pdfDoc.GetNumberOfPages(); pageNum++)
            {
                var listener = new ImageTextMatchingListener(pageNum);
                var processor = new PdfCanvasProcessor(listener);
                processor.ProcessPageContent(pdfDoc.GetPage(pageNum));

                listener.MatchTextToImages();
                allMatches.AddRange(listener.ImageTextMatches);

                var pageResult = new PdfImageResult { PageNumber = pageNum };
                var blobPath = $"{pdfPath}/{pdfName}";

                foreach (var match in listener.ImageTextMatches)
                {
                    //string imageFileName = $"Image_{imageCounter++}.jpg";
                    string imageFileName = $"page-{pageNum}-img-{Guid.NewGuid():N}.jpg";

                    //string fullPath = Path.Combine(imageOutputDir, imageFileName);
                    //var blobPath = $"{pdfPath}/{pdfName}";

                    //File.WriteAllBytes(fullPath, match.ImageBytes);
                    using var imgStream = new MemoryStream(match.ImageBytes);
                    await blobStorageService.UploadFileAsync(blobPath, imageFileName, imgStream);

                    pageResult.Images.Add(new ImageInfo
                    {
                        ImageName = imageFileName,
                        Bounds = $"{match.ImageBounds.GetX()},{match.ImageBounds.GetY()},{match.ImageBounds.GetWidth()},{match.ImageBounds.GetHeight()}",
                        Text = match.MatchedText ?? ""
                    });
                }

                if (pageResult.Images.Any())
                    results.Add(pageResult);
            }

            return JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });

            foreach (var match in allMatches)
            {
                Console.WriteLine($"Page {match.PageNumber} | Image at {match.ImageBounds}");
                Console.WriteLine($"Matched Text ➜ {match.MatchedText ?? "[No matching text found]"}\n");
            }

            /*int j = 0;

            Console.WriteLine($"Total images: {images.Count}");

            foreach (var img in images)
            {
                Console.WriteLine($"   🖼️  Image #{j++}:");
                Console.WriteLine($"      📐 Size = {img.Bounds.GetWidth()} x {img.Bounds.GetHeight()}");
                Console.WriteLine($"      📐 X & Y = {img.Bounds.GetX()} x {img.Bounds.GetY()}");
            }*/
        }

        private static List<PositionedImage> ExtractAllImages(PdfDocument pdfDoc)
        {
            var images = new List<PositionedImage>();

            List<PdfImageResult> results = new();
            List<ImageWithText> allMatches = new();
            int imageCounter = 1;

            for (int pageNum = 1; pageNum <= pdfDoc.GetNumberOfPages(); pageNum++)
            {
                var listener = new ImageTextMatchingListener(pageNum);
                var processor = new PdfCanvasProcessor(listener);
                processor.ProcessPageContent(pdfDoc.GetPage(pageNum));

                listener.MatchTextToImages();
                allMatches.AddRange(listener.ImageTextMatches);

                var pageResult = new PdfImageResult { PageNumber = pageNum };

                foreach (var match in listener.ImageTextMatches)
                {
                    string imageFileName = $"Image_{imageCounter++}.jpg";
                    //string fullPath = Path.Combine(imageOutputDir, imageFileName);
                    //File.WriteAllBytes(fullPath, match.ImageBytes);

                    pageResult.Images.Add(new ImageInfo
                    {
                        ImageName = imageFileName,
                        Bounds = $"{match.ImageBounds.GetX()},{match.ImageBounds.GetY()},{match.ImageBounds.GetWidth()},{match.ImageBounds.GetHeight()}",
                        Text = match.MatchedText ?? ""
                    });
                }

                if (pageResult.Images.Any())
                    results.Add(pageResult);
            }

            Console.WriteLine(JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));

            foreach (var match in allMatches)
            {
                Console.WriteLine($"Page {match.PageNumber} | Image at {match.ImageBounds}");
                Console.WriteLine($"Matched Text ➜ {match.MatchedText ?? "[No matching text found]"}\n");
            }

            return images;
        }

        private static List<PositionedTextBlock> ExtractAllText(PdfDocument pdfDoc)
        {
            var allText = new List<PositionedTextBlock>();

            for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
            {
                var strategy = new TextLocationExtractionStrategy(i);
                var processor = new PdfCanvasProcessor(strategy);
                processor.ProcessPageContent(pdfDoc.GetPage(i));
                allText.AddRange(strategy.TextBlocks);
            }

            return allText;
        }

        private static List<ImageTextAssociation> OLD_AssociateImagesWithText(List<PositionedImage> images, List<PositionedTextBlock> textBlocks, string outputDir)
        {
            var associations = new List<ImageTextAssociation>();

            for (int i = 0; i < images.Count; i++)
            {
                var image = images[i];

                // Try to find a caption-style label (e.g., .jpg filename or "Taken By")
                var label = textBlocks.FirstOrDefault(tb =>
                    tb.Text.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                    tb.Text.Contains("Taken By", StringComparison.OrdinalIgnoreCase));

                // Save image
                var imagePath = System.IO.Path.Combine(outputDir, $"Image_{image.Index:D3}.jpg");
                File.WriteAllBytes(imagePath, image.ImageBytes);

                associations.Add(new ImageTextAssociation
                {
                    ImageIndex = image.Index,
                    OutputImagePath = imagePath,
                    TextLabel = label?.Text ?? "(No label found)"
                });

                Console.WriteLine($"✅ Image {image.Index} paired with text: {label?.Text}");
            }

            return associations;
        }

        private static List<ImageTextAssociation> OLD_OLD_AssociateImagesWithText(List<PositionedImage> images, List<PositionedTextBlock> textBlocks, string outputDir)
        {
            var associations = new List<ImageTextAssociation>();

            // Extract label candidates (filenames or text captions)
            var candidateLabels = textBlocks
                .Where(tb =>
                    tb.Text.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                    tb.Text.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    tb.Text.Contains("Taken By", StringComparison.OrdinalIgnoreCase))
                .Select(tb => tb.Text)
                .Distinct()
                .ToList();

            for (int i = 0; i < images.Count; i++)
            {
                var image = images[i];
                var label = candidateLabels.ElementAtOrDefault(i); // match in order

                string fileName = $"Image_{image.Index:D3}.jpg";
                string outputPath = System.IO.Path.Combine(outputDir, fileName);

                try
                {
                    File.WriteAllBytes(outputPath, image.ImageBytes);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Failed to save image {image.Index}: {ex.Message}");
                    continue;
                }

                associations.Add(new ImageTextAssociation
                {
                    ImageIndex = image.Index,
                    TextLabel = label ?? "(No label found)",
                    OutputImagePath = outputPath
                });

                Console.WriteLine($"✅ Image {image.Index} paired with text: {label ?? "None"}");
            }

            return associations;
        }

        private static List<ImageTextAssociation> AssociateImagesWithText(List<PositionedImage> images, List<PositionedTextBlock> textBlocks, string outputDir)
        {
            var associations = new List<ImageTextAssociation>();

            // Pre-filter only label-like text blocks
            var candidateLabels = textBlocks
                .Where(tb =>
                    tb.Text.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                    tb.Text.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    tb.Text.Contains("Taken By", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(tb => tb.Bounds.GetY()) // higher on page = earlier
                .ToList();

            for (int i = 0; i < images.Count; i++)
            {
                var image = images[i];
                var imagePath = System.IO.Path.Combine(outputDir, $"Image_{image.Index:D3}.jpg");

                // Save image
                File.WriteAllBytes(imagePath, image.ImageBytes);

                // Try find closest label (assume image i appears after label i)
                var label = candidateLabels.ElementAtOrDefault(i)?.Text;

                associations.Add(new ImageTextAssociation
                {
                    ImageIndex = image.Index,
                    OutputImagePath = imagePath,
                    TextLabel = label ?? "(No label found)"
                });

                Console.WriteLine($"✅ Image {image.Index} paired with text: {label ?? "None"}");
            }

            return associations;
        }

    }
}