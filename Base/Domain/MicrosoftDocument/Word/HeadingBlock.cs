using CS.Base.Enums.MicrosoftDocument.Word;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class HeadingBlock : Block
    {
        public HeadingBlock()
        {
            Type = BlockType.Heading;
        }

        public string Text { get; set; }

        public int Level { get; set; } // 1 → H1, 2 → H2
    }
}
