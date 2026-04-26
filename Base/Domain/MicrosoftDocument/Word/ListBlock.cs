using CS.Base.Enums.MicrosoftDocument.Word;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class ListBlock : Block
    {
        public ListBlock()
        {
            Type = BlockType.List;
        }

        public bool IsOrdered { get; set; }
        public int? NumId { get; set; }
        public List<ListItem> Items { get; set; } = new();
    }
}
