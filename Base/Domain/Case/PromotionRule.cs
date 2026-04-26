using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public record PromotionRule(
        string FieldPath,              // e.g. "CaseIdentity.CaseNumber"
        double AutoPromoteThreshold,   // e.g. 0.95
        double ReviewThreshold         // e.g. 0.70
    );
}
