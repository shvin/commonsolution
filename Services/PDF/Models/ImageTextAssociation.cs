using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.iText.Models
{
    public class ImageTextAssociation
    {
        public int ImageIndex { get; set; }
        public string TextLabel { get; set; }
        public string OutputImagePath { get; set; }
    }
}
