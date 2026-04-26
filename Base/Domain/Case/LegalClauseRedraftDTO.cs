using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class LegalClauseRedraftDTO
    {
        public string RedraftedClause { get; set; }

        public List<string> DraftingNotes { get; set; }

        public bool MeaningChanged { get; set; }

        public string ConfidenceLevel { get; set; }
    }
}
