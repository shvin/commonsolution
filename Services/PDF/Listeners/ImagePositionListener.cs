using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Geom;
using iText.IO.Image;
using System;
using System.Collections.Generic;
using CS.Services.iText.Models;

namespace CS.Services.iText.Listeners
{
    public class ImagePositionListener : IEventListener
    {
        private readonly int _pageNumber;
        public List<ImageLocation> Images { get; } = new();

        public ImagePositionListener(int pageNumber)
        {
            _pageNumber = pageNumber;
        }

        public ICollection<EventType> GetSupportedEvents()
            => new HashSet<EventType> { EventType.RENDER_IMAGE };

        public void EventOccurred(IEventData data, EventType type)
        {
            if (type != EventType.RENDER_IMAGE) return;

            var renderInfo = (ImageRenderInfo)data;
            var ctm = renderInfo.GetImageCtm();

            var bbox = new Rectangle(
                ctm.Get(Matrix.I31),
                ctm.Get(Matrix.I32),
                ctm.Get(Matrix.I11),
                ctm.Get(Matrix.I22));

            try
            {
                var image = renderInfo.GetImage();
                if (image != null)
                {
                    Images.Add(new ImageLocation
                    {
                        BoundingBox = bbox,
                        ImageBytes = image.GetImageBytes(true),
                        PageNumber = _pageNumber
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Image extraction failed on page {_pageNumber}: {ex.Message}");
            }
        }
    }
}