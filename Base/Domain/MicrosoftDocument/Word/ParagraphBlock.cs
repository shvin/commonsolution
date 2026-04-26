using CS.Base.Enums.MicrosoftDocument.Word;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class ParagraphBlock : Block
    {
        public ParagraphBlock()
        {
            Type = BlockType.Paragraph;
        }

        public string Text { get; set; }

        public string Alignment { get; set; } = "left"; // left, center, right

        public bool Bold { get; set; }

        public bool Italic { get; set; }

        public int ParagraphIndex { get; set; }
    }
}
