using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class FNOLDto
    {
        public string PublicId { get; set; } = default!;
        public string Source { get; set; } = default!;
        public string CaseTitle { get; set; } = default!;
        public string CaseNumber { get; set; } = default!;
        public string CaseType { get; set; } = default!;
        public string CourtName { get; set; } = default!;
        public string JudgeName { get; set; } = default!;
        public string Status { get; set; } = default!;
        public DateTime FilingDate { get; set; } = default!; // Formatted string like "03-Jun-2025"
        public DateTime JudgmentDate { get; set; } = default!;
        public double DecretalAmount { get; set; } = default!;
        public double InterestRate { get; set; } = default!;
        public double CostsAwarded { get; set; } = default!;
        public List<LegalCaseAttachmentDto> Attachments { get; set; } = new List<LegalCaseAttachmentDto>();
    }
}
