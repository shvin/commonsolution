using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.iText.Models
{
    public class ImageTextPair
    {
        public PositionedImage Image { get; set; }
        public List<PositionedTextBlock> NearbyTextBlocks { get; set; } = new();
    }
}
