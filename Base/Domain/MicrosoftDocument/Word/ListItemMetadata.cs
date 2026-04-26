using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class ListItemMetadata
    {
        public int? Number { get; set; } // for ordered lists

        public string Prefix { get; set; } // (a), (i), etc.
    }
}
