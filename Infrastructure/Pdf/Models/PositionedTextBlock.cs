using iText.Kernel.Geom;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.iText.Models
{
    public class PositionedTextBlock
    {
        public int PageNumber { get; set; }
        public string Text { get; set; }
        public Rectangle Bounds { get; set; }
    }
}
