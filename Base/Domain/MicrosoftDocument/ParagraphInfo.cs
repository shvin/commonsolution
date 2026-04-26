using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument
{
    public class ParagraphInfo
    {
        public string Text { get; set; }
        public int? NumberingLevel { get; set; }
        public string NumberingText { get; set; }
        public string Style { get; set; }
        public int IndentLevel { get; set; }

        public int? NumberingId { get; set; }

        public string ResolvedNumber { get; set; }
    }
}
