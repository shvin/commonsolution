using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities.Common;

namespace CS.Base.Entities.SaaS
{
    public class TenantPlanFeatureLimit : BaseEntity
    {
        // Foreign Key to TenantPlanFeature
        public int TenantPlanFeatureId { get; set; }
        public LimitType LimitType { get; set; }
        public int Value { get; set; }

        public TimeScope TimeScope { get; set; }
    }
}
