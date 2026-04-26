using CS.Base.Domain.Case;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Case
{
    public static class CasePromotionRules
    {
        public static readonly IReadOnlyList<PromotionRule> Rules = new[]
        {
            new PromotionRule("CaseIdentity.CaseNumber", AutoPromoteThreshold: 0.95, ReviewThreshold: 0.70),
            new PromotionRule("CaseIdentity.CaseTitle", AutoPromoteThreshold:0.90, ReviewThreshold: 0.70),
            new PromotionRule("CaseIdentity.CauseTitle", AutoPromoteThreshold: 0.90, ReviewThreshold: 0.75),
            new PromotionRule("Court.Name", AutoPromoteThreshold: 0.95, ReviewThreshold: 0.80),
            new PromotionRule("Court.JurisdictionType", AutoPromoteThreshold: 0.90, ReviewThreshold: 0.75),
            new PromotionRule("Classification.Category", AutoPromoteThreshold: 0.85, ReviewThreshold: 0.70)
        };
    }
}
