using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class BlockMetadata
    {
        public string StyleId { get; set; }

        public int? NumberingId { get; set; }

        public int? NumberingLevel { get; set; }

        public Dictionary<string, object> Extensions { get; set; } = new();
    }
}
