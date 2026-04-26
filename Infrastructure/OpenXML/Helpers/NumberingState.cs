using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    public class NumberingState
    {
        public Dictionary<int, int> Counters { get; set; } = new();
    }
}
