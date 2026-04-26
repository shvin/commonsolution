using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class DocumentBatch
    {
        public int StartPage { get; set; }
        public int EndPage { get; set; }

        /// <summary>
        /// Path to the split file in blob storage.
        /// </summary>
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public Boolean IsFirstPagesExcerpt { get; set; } = false;
        public Boolean IsLastPagesExcerpt { get; set; } = false;

        /// <summary>
        /// Optional metadata (page count, OCR hints, etc.)
        /// </summary>
        public Dictionary<string, string> Metadata { get; set; }
            = new Dictionary<string, string>();
    }
}
