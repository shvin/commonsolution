using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class AttachmentDto
    {
        public string FileName { get; set; }
        public string FilePublicId { get; set; }
        public string Url { get; set; }
        public DateTime UploadedOn { get; set; }
    }
}
