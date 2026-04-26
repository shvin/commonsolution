using CS.Base.Enums.MicrosoftDocument.Word;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class TableBlock : Block
    {
        public TableBlock()
        {
            Type = BlockType.Table;
        }

        public List<TableRow> Rows { get; set; } = new();
    }
}
