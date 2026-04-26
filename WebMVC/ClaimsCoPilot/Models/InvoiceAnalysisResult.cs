using System.Text.Json.Serialization;

namespace ClaimsCoPilot.Models
{
    // The main result object we expect from Gemini
    public class InvoiceAnalysisResult
    {
        [JsonPropertyName("isAuthentic")]
        public bool IsAuthentic { get; set; }

        [JsonPropertyName("confidenceScore")]
        public int ConfidenceScore { get; set; }

        [JsonPropertyName("riskLevel")]
        public string RiskLevel { get; set; }

        [JsonPropertyName("summary")]
        public string Summary { get; set; }

        [JsonPropertyName("detailedReasoning")]
        public List<string> DetailedReasoning { get; set; }

        [JsonPropertyName("redFlags")]
        public List<string> RedFlags { get; set; }

        [JsonPropertyName("extractedMerchant")]
        public string ExtractedMerchant { get; set; }

        [JsonPropertyName("extractedMerchantAddress")]
        public string ExtractedMerchantAddress { get; set; }

        [JsonPropertyName("extractedDate")]
        public string ExtractedDate { get; set; }

        [JsonPropertyName("extractedTotal")]
        public string ExtractedTotal { get; set; }

        [JsonPropertyName("vendorVerification")]
        public VendorVerification VendorVerification { get; set; }
    }
    public class VendorVerification
    {
        [JsonPropertyName("isVerified")]
        public bool IsVerified { get; set; }

        [JsonPropertyName("notes")]
        public string Notes { get; set; }

        [JsonPropertyName("groundingUrls")]
        public List<string> GroundingUrls { get; set; }
    }
}
