using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Models
{
    public class ClassificationResponse
    {
        [JsonPropertyName("classification")]
        public string Classification { get; set; } = default!;

        [JsonPropertyName("type")]
        public string Type { get; set; } = default!;

        [JsonPropertyName("confidence_score")]
        public double ConfidenceScore { get; set; }

        [JsonPropertyName("explanation")]
        public string Explanation { get; set; } = default!;
    }
}
