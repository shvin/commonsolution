using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.ClassificationAI
{
    public class DocumentClassificationResult
    {
        public string Classification { get; set; } = default!;
        public string Type { get; set; } = default!;
        public double ConfidenceScore { get; set; }
        public string Explanation { get; set; } = default!;
        public string category { get; set; } = default!;
        public string subtype { get; set; } = default!;
        public double confidence { get; set; }
        public string reasoning { get; set; } = default!;
    }
}
