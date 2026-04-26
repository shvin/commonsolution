using CS.Base.Entities.Common;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS.Template
{
    public class TemplatePlan : BaseEntity
    {
        public PlanType Code { get; set; } = PlanType.Free;    // e.g., "Free", "Standard", "Enterprise"
        public string Description { get; set; } = default!;

        public ICollection<TemplatePlanFeature> TemplatePlanFeatures { get; set; } = new List<TemplatePlanFeature>();
    }
}
