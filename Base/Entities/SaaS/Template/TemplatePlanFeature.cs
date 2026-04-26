using CS.Base.Entities.Common;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS.Template
{
    public class TemplatePlanFeature : BaseEntity
    {
        public int TemplatePlanId { get; set; }
        public TemplatePlan TemplatePlan { get; set; } = default!;

        public string Code { get; set; }
        public string Description { get; set; } = default!;

        public ICollection<TemplatePlanFeatureLimit> TemplatePlanFeatureLimits { get; set; } = new List<TemplatePlanFeatureLimit>();
    }
}
