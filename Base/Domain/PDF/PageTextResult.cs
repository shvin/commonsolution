using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.PDF
{
    public class PageTextResult
    {
        public int PageNumber { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}
