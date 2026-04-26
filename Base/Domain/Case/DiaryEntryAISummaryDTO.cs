using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class DiaryEntryAISummaryDTO
    {
        [JsonPropertyName("EntryTitle")]
        public string EntryTitle { get; set; }

        [JsonPropertyName("OneLineSummary")]
        public string OneLineSummary { get; set; }

        [JsonPropertyName("Category")]
        public string Category { get; set; }

        [JsonPropertyName("IsUrgent")]
        public bool IsUrgent { get; set; }

        // Optional: If you want to capture the NextActionDate from the previous prompt
        [JsonPropertyName("NextActionDate")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? NextActionDate { get; set; }
        
        [JsonPropertyName("AIInsights")]
        public DiaryEntryAIInsightsDTO? AIInsights { get; set; }
    }
    public class DiaryEntryAIInsightsDTO
    {
        [JsonPropertyName("ProceduralStage")]
        public string ProceduralStage { get; set; } = default!;

        [JsonPropertyName("KeyLegalImplication")]
        public string KeyLegalImplication { get; set; } = default!;

        [JsonPropertyName("RiskLevel")]
        public string RiskLevel { get; set; } = default!; // Low | Medium | High

        [JsonPropertyName("RecommendedActions")]
        public List<string> RecommendedActions { get; set; } = new();

        [JsonPropertyName("DeadlineOrNextDate")]
        public string DeadlineOrNextDate { get; set; } = "Not specified";

        [JsonPropertyName("ConfidenceLevel")]
        public string ConfidenceLevel { get; set; } = default!;
    }
}
