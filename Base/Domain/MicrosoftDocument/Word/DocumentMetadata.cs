using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class DocumentMetadata
    {
        public string Author { get; set; }

        public string Version { get; set; } = "1.0";

        public Dictionary<string, string> Custom { get; set; } = new();
    }
}
