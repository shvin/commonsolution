using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class ExtractedPageImage
    {
        public int ImageIndex { get; set; }
        public byte[] ImageBytes { get; set; } = [];
    }
}
