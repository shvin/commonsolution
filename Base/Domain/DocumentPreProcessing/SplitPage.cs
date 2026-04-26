using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class SplitPage
    {
        public int PageNumber { get; set; }
        public byte[] Bytes { get; set; }
    }
}
