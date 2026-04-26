using iText.Kernel.Geom;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.iText.Models
{
    public class ImageWithText
    {
        public int PageNumber { get; set; }
        public Rectangle ImageBounds { get; set; }
        public string? MatchedText { get; set; }
        public byte[]? ImageBytes { get; set; }  // 👈 Needed to support MemoryStream usage
    }
}
