using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenXML.ViewModel
{
    public class DocumentTreeNode
    {
        public string Id { get; set; }
        public string Type { get; set; } // "Heading", "ListItem", "Paragraph"
        public string Prefix { get; set; } // e.g. "1.", "1.1."
        public string Text { get; set; }
        public int ParagraphIndex { get; set; }

        // This gives your Web UI the nested structure!
        public List<DocumentTreeNode> Children { get; set; } = new();
    }
}
