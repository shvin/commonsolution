using DiffPlex.DiffBuilder.Model;

namespace LegalCoPilot.Models
{
    public class ClauseDiffViewModel
    {
        public string ClauseReference { get; set; }
        public string RiskLevel { get; set; }
        public string RiskCategory { get; set; }
        public string RiskExplanation { get; set; }
        public string NegotiationJustification { get; set; }

        public string OriginalText { get; set; }      // ADD THIS
        public string RevisedText { get; set; }       // ADD THIS

        public SideBySideDiffModel DiffModel { get; set; }
    }
}
