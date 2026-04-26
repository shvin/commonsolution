using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain
{
    public class MetricDetail
    {
        public string? Value { get; set; }
        public string? Notes { get; set; }
        public string? Reasoning { get; set; }
        public List<string>? References { get; set; }
        public string? ConfidenceLabel { get; set; }
        public double? ConfidenceValue { get; set; }
    }
}
