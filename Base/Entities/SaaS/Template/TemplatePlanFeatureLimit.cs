using CS.Base.Entities.Common;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS.Template
{
    public class TemplatePlanFeatureLimit : BaseEntity
    {
        public int TemplatePlanFeatureId { get; set; }
        public TemplatePlanFeature TemplatePlanFeature { get; set; } = default!;

        public LimitType LimitType { get; set; }
        public int Value { get; set; }
        public TimeScope TimeScope { get; set; }
    }
}
