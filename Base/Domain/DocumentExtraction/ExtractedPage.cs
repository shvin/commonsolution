using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class ExtractedPage
    {
        public int StartPageNumber { get; set; }
        public int EndPageNumber { get; set; }
        public int PageNumber { get; set; }

        /// <summary>
        /// Raw extracted text of the page.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Optional: Represents text extracted using OCR (Azure DI, Vision API, etc.).
        /// </summary>
        public bool IsFromOCR { get; set; }

        /// <summary>
        /// Optional bounding boxes (from Azure DI).
        /// </summary>
        public List<ExtractedSpan> Spans { get; set; } = new();

        /// <summary>
        /// Optional embedded images detected on that page.
        /// </summary>
        public List<ExtractedPageImage> Images { get; set; } = new();
    }
}
