using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class LegalCaseDiaryEntryDto
    {
        public string RowKey { get; set; } = default!;
        public string PublicId { get; set; } = default!;
        public string LegalCasePublicId { get; set; } = default!;
        public string Content { get; set; } = default!;
        public string Title { get; set; } = string.Empty;
        public string AISummary { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsUrgent { get; set; } = false;
        public string NextActionDate { get; set; } = string.Empty;
        public bool IsProcessing { get; set; } = true;
        public string ProceduralStage { get; set; } = default!;
        public string KeyLegalImplication { get; set; } = default!;
        public string RiskLevel { get; set; } = default!; // Low | Medium | High
        public List<string> RecommendedActions { get; set; } = new();
        public string DeadlineOrNextDate { get; set; } = "Not specified";
        public string ConfidenceLevel { get; set; } = default!;
        public string UpdatedBy { get; set; } = default!;
        public string CreatedBy { get; set; } = default!;
        public DateTime CreatedOn { get; set; } = default!; // Formatted string like "03-Jun-2025"
        public DateTime? UpdatedOn { get; set; } = default!;
    }
}
