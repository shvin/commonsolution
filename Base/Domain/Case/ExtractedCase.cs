using CS.Base.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Models
{
    public class ExtractedCase
    {
        [JsonPropertyName("CaseTitle")]
        public StringField CaseTitle { get; set; }

        [JsonPropertyName("CaseNumber")]
        public StringField CaseNumber { get; set; }
        
        [JsonPropertyName("CauseTitle")]
        public StringField CauseTitle { get; set; }

        [JsonPropertyName("CaseType")]
        public StringField CaseType { get; set; }

        [JsonPropertyName("CourtName")]
        public StringField CourtName { get; set; }

        [JsonPropertyName("JudgeName")]
        public StringField JudgeName { get; set; }

        [JsonPropertyName("Status")]
        public StringField CaseStatus { get; set; }

        [JsonPropertyName("FilingDate")]
        public StringField CaseFilingDate { get; set; }

        [JsonPropertyName("JudgmentDate")]
        public StringField CaseJudgmentDate { get; set; }

        [JsonPropertyName("DecretalAmount")]
        public NumericField DecretalAmount { get; set; }

        [JsonPropertyName("InterestRate")]
        public NumericField InterestRate { get; set; }

        [JsonPropertyName("CostsAwarded")]
        public NumericField CostsAwarded { get; set; }
    }
}
