using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Canvas.Parser;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using iText.Kernel.Geom;
using CS.Services.iText.Models;

namespace CS.Services.PDF.Listeners
{
    public class ImageTextMatchingListener : IEventListener
    {
        private readonly int _pageNumber;
        public List<ImageWithText> ImageTextMatches { get; } = new();
        private readonly List<(Rectangle bbox, string text)> _textBoxes = new();

        public ImageTextMatchingListener(int pageNumber)
        {
            _pageNumber = pageNumber;
        }

        public ICollection<EventType> GetSupportedEvents() =>
            new HashSet<EventType> { EventType.RENDER_IMAGE, EventType.RENDER_TEXT };

        public void EventOccurred(IEventData data, EventType type)
        {
            switch (type)
            {
                case EventType.RENDER_IMAGE:
                    var imageInfo = (ImageRenderInfo)data;
                    var ctm = imageInfo.GetImageCtm();

                    var imageRect = new Rectangle(
                        ctm.Get(Matrix.I31),
                        ctm.Get(Matrix.I32),
                        ctm.Get(Matrix.I11),
                        ctm.Get(Matrix.I22)
                    );

                    // 👇 Extract the image bytes here
                    byte[]? imageBytes = null;
                    try
                    {
                        var imageObj = imageInfo.GetImage(); // returns PdfImageXObject
                        if (imageObj != null)
                        {
                            imageBytes = imageObj.GetImageBytes(true); // decoded
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Failed to extract image bytes: {ex.Message}");
                    }

                    ImageTextMatches.Add(new ImageWithText
                    {
                        PageNumber = _pageNumber,
                        ImageBounds = imageRect,
                        ImageBytes = imageBytes
                    });
                    break;

                case EventType.RENDER_TEXT:
                    var textInfo = (TextRenderInfo)data;
                    var bbox = textInfo.GetDescentLine().GetBoundingRectangle();
                    var text = textInfo.GetText();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        _textBoxes.Add((bbox, text));
                    }
                    break;
            }
        }

        public void MatchTextToImages()
        {
            foreach (var img in ImageTextMatches)
            {
                float imgRight = img.ImageBounds.GetRight();
                float imgBottom = img.ImageBounds.GetBottom();
                float imgTop = img.ImageBounds.GetTop();

                var matches = _textBoxes
                    .Where(tb =>
                        tb.bbox.GetX() > imgRight &&
                        tb.bbox.GetBottom() < imgTop &&
                        tb.bbox.GetTop() > imgBottom)
                    .OrderBy(tb => tb.bbox.GetX()) // nearest to the image on the right
                    .ThenByDescending(tb => tb.bbox.GetTop())
                    .ToList();

                img.MatchedText = matches.Count > 0 ? string.Join(" ", matches.Select(m => m.text)) : null;
            }
        }
    }
}
