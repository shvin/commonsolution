using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Models
{
    public class NewCaseRequest
    {
        public string CaseTitle { get; set; } = default!;
        public string CaseNumber { get; set; } = default!;
        public string CaseType { get; set; } = default!;
        public string CourtName { get; set; } = default!;
        public string JudgeName { get; set; } = default!;
        public DateTime FilingDate { get; set; }
        public DateTime JudgmentDate { get; set; }
        public double DecretalAmount { get; set; }
        public double InterestRate { get; set; }
        public double CostsAwarded { get; set; }
        public string CreatedBy { get; set; } = "console";
    }
}
