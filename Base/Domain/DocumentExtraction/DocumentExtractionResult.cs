using CS.Base.Domain.DocumentAI.Models;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class DocumentExtractionResult
    {
        /// <summary>
        /// All extracted pages from the document.
        /// </summary>
        public List<ExtractedPage> Pages { get; set; } = new();
        public List<DocumentPage> DocumentPages { get; set; } = new();
        /// <summary>
        /// Combined full text of all pages, useful for case creation & QA.
        /// </summary>
        public string FullText =>
            string.Join("\n", Pages.OrderBy(p => p.PageNumber).Select(p => p.Text));

        public string DocumentPagesFullText =>
            string.Join("\n", DocumentPages.OrderBy(p => p.PageNumber).Select(p => p.Text));

        /// <summary>
        /// Convenience property: whether OCR was used.
        /// </summary>
        public bool UsedOCR =>
            Pages.Any(p => p.IsFromOCR);

        /// <summary>
        /// Convenience: Total number of pages extracted.
        /// </summary>
        public int PageCount => Pages.Count;
    }
}
