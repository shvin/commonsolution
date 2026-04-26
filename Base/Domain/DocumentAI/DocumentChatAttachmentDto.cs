using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentAI
{
    public class DocumentChatAttachmentDto
    {
        public string PublicId { get; set; } = default!;
        public string? DocumentChatPublicId { get; set; }

        public string FileUrl { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;

        public string WorkflowExecutionPublicId { get; set; } = string.Empty;

        public bool IsIndexed { get; set; }
        public ExtractionStatus IndexingStatus { get; set; }
        public string IndexingError { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }
}
