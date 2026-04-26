using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class ClauseEditResultDTO
    {
        public string EditedClause { get; set; }

        public string EditType { get; set; }

        public List<string> ChangesSummary { get; set; }

        public bool MeaningChanged { get; set; }

        public string RiskLevel { get; set; }

        public string ConfidenceLevel { get; set; }
    }
}
