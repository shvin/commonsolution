using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class PromotionResult
    {
        public bool AnyPromoted { get; set; }
        public bool RequiresHumanReview { get; set; }

        public List<string> PromotedFields { get; set; } = new();
        public List<string> ReviewRequiredFields { get; set; } = new();
    }
}
