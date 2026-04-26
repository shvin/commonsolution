using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class ListItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Text { get; set; }

        public int Level { get; set; } = 0; // nesting level

        public ListItemMetadata Metadata { get; set; } = new();

        public int ParagraphIndex { get; set; } = 0;
    }
}
