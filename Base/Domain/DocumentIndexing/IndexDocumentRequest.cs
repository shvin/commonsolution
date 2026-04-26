using CS.Base.Domain.DocumentAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentIndexing
{
    public class IndexDocumentRequest
    {
        public string TenantId { get; set; } = string.Empty;

        public string EntityId { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string DocumentId { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;           // final extracted text
        public string? RawJson { get; set; }                        // optional structured data
        public List<string>? Pages { get; set; }                    // per-page text (optional)
        public Dictionary<string, string>? Metadata { get; set; }   // caseId, fileName, etc.

        public string Provider { get; set; } = "pinecone";          // or "azure"

        public List<DocumentPage> DocumentPages { get; set; } = new();
    }
}
