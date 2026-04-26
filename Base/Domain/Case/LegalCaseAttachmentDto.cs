using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class LegalCaseAttachmentDto
    {
        public string FilePublicId { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
        public string WorkflowExecutionPublicId { get; set; } = string.Empty;
        public Boolean IsIndexed { get; set; } = true;
        public DateTime UploadedOn { get; set; }
    }
}
