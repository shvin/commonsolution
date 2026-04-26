using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument.Word
{
    public class TableRow
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public List<TableCell> Cells { get; set; } = new();
    }
}
