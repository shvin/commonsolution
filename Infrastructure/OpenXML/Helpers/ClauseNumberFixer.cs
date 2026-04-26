using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    public class ClauseNumberFixer : INumberingNormalizer
    {
        public void Normalize(List<Clause> clauses)
        {
            if (HasValidNumbering(clauses))
                return; // ✅ DO NOTHING

            NormalizeLevel(clauses, "");
        }
        bool HasValidNumbering(List<Clause> clauses)
        {
            int count = clauses.Count(c => !string.IsNullOrEmpty(c.Number));
            return count > clauses.Count * 0.7;
        }
        void NormalizeLevel(List<Clause> clauses, string prefix)
        {
            int counter = 1;

            foreach (var clause in clauses)
            {
                clause.Number = string.IsNullOrEmpty(prefix)
                    ? counter.ToString()
                    : $"{prefix}.{counter}";

                NormalizeLevel(clause.Children, clause.Number);

                counter++;
            }
        }
    }
}
