using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class ExtractedEstimate
    {
        [JsonPropertyName("estimate")]
        public List<EstimateLevel> Estimate { get; set; }
    }

    public class EstimateLevel
    {
        [JsonPropertyName("level")]
        public string Level { get; set; }

        [JsonPropertyName("section")]
        public string Section { get; set; }

        [JsonPropertyName("page")]
        public int Page { get; set; }

        [JsonPropertyName("line_items")]
        public List<LineItem> LineItems { get; set; }
    }

    public class LineItem
    {
        [JsonPropertyName("CAT")]
        public string Category { get; set; }

        [JsonPropertyName("SEL")]
        public string Selector { get; set; }

        [JsonPropertyName("CALC")]
        public string CalculationFactor { get; set; }

        [JsonPropertyName("ACT_DESC")]
        public string Description { get; set; }

        [JsonPropertyName("QTY")]
        public string Quantity { get; set; }

        [JsonPropertyName("REMOVE")]
        public string RemoveCost { get; set; }

        [JsonPropertyName("REPLACE")]
        public string ReplaceCost { get; set; }

        [JsonPropertyName("TAX")]
        public string Tax { get; set; }

        [JsonPropertyName("OP")]
        public string OverheadAndProfit { get; set; }

        [JsonPropertyName("TOTAL")]
        public string TotalCost { get; set; }
    }

}
