using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class DocumentRanges<T>
    {
        public List<T> First { get; set; } = new();
        public List<T> Core { get; set; } = new();
        public List<T> Last { get; set; } = new();

        public bool HasCore => Core.Count > 0;
        public bool HasLast => Last.Count > 0;
    }
}
