namespace GeminiFNOL.Models
{
    public class ClaimRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Processing"; // Processing, Verified, Flagged

        // AI Extracted Data
        public string PolicyNumber { get; set; }
        public string ClaimantName { get; set; }
        public string IncidentDate { get; set; }
        public string EstimatedLoss { get; set; }
        public string IncidentDescription { get; set; }

        // Risk Analysis
        public string RiskLevel { get; set; } // LOW, MEDIUM, HIGH
        public int ConfidenceScore { get; set; }
        public List<string> RiskFactors { get; set; } = new List<string>();
        public string Reasoning { get; set; }
    }
}
