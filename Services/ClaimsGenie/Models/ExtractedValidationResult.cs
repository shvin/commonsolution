using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Models
{
    public class ExtractedValidationResult
    {
        [JsonPropertyName("validation_points")]
        public List<ValidationPoint> ValidationPoints { get; set; }

        [JsonPropertyName("summary_conclusion")]
        public string SummaryConclusion { get; set; }

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }
        
        [JsonPropertyName("guideline_reference")]
        public string GuidelineReference { get; set; }

        [JsonPropertyName("final_verdict")]
        public string FinalVerdict { get; set; } // Only: Compliant, Minor Deviations, Need Manual Review, Non-Compliant
    }

    public class ValidationPoint
    {
        [JsonPropertyName("point")]
        public string Point { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } // e.g., "✅ Compliant", "⚠️ Minor Deviations"

        [JsonPropertyName("notes")]
        public string Notes { get; set; }
    }

}
