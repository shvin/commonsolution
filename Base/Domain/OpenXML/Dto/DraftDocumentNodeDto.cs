using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenXML.Dto
{
    public class DraftDocumentNodeDto
    {
        public string NodeId { get; set; }
        public string ParentNodeId { get; set; }

        public int OrderIndex { get; set; }
        public int Level { get; set; }

        public string NodeNumber { get; set; }
        public string Heading { get; set; }

        public string PlainText { get; set; }
        public string OpenXmlFragment { get; set; }

        public bool IsClause { get; set; }
    }
}
