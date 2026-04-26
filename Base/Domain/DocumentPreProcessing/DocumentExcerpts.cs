using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class DocumentExcerpts<T>
    {
        public List<T> First { get; set; } = new();
        public List<T> Last { get; set; } = new();
    }
}
