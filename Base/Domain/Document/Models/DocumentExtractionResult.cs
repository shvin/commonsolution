using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentAI.Models
{
    public class DocumentExtractionResult
    {
        public Guid DocumentId { get; set; } = Guid.NewGuid();
        public string FileName { get; set; } = default!;
        public string BlobName { get; set; } = default!;
        public List<DocumentPage> Pages { get; set; } = new();
        public string ExtractedText { get; set; } = default!;
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    }
    public class DocumentPage
    {
        public int PageNumber { get; set; }
        public string Text { get; set; } = default!;
        public string SectionTitle { get; set; } = default!;
    }
}
