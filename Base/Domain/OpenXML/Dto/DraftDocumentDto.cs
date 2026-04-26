using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenXML.Dto
{
    public class DraftDocumentDto
    {
        public string DocumentId { get; set; }
        public string TenantId { get; set; }

        public string FileName { get; set; }
        public string BlobPath { get; set; }

        public List<DraftDocumentVersionDto> Versions { get; set; } = new();
    }
}
