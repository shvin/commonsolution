using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenXML.Dto
{
    public class DraftDocumentVersionDto
    {
        public string VersionId { get; set; }
        public int VersionNumber { get; set; }

        public string CreatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        public List<DraftDocumentNodeDto> Nodes { get; set; } = new();
    }
}
