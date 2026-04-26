using CS.Base.Enums.MicrosoftDocument.Word;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class TextChange
    {
        public TextChangeType Type { get; set; }
        public string Text { get; set; }
    }
}
