using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class TableCell
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Text { get; set; }

        public int ColSpan { get; set; } = 1;

        public int RowSpan { get; set; } = 1;
    }
}
