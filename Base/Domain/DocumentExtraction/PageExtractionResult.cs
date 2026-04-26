using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class PageExtractionResult
    {
        public int StartPageNumber { get; set; }
        public int EndPageNumber { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public Boolean IsFirstPagesExcerpt { get; set; } = false;
        public Boolean IsLastPagesExcerpt { get; set; } = false;
        public string RawMarkdown { get; set; } = string.Empty;   // from Doc Intel
        public string RawText { get; set; } = string.Empty;       // fallback plain text
        public List<string> Items { get; set; } = new();          // extracted inventory/legal items
    }
}
