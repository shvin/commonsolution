using CS.Domain.Enums;
using CS.Base.Entities.SaaS.Template;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities.Common;

namespace CS.Base.Entities.SaaS
{
    public class TenantPlanFeature : BaseEntity
    {
        // Foreign Key to TenantPlan
        public int TenantPlanId { get; set; }
        //public TenantPlan TenantPlan { get; set; } = default!;
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public ICollection<TenantPlanFeatureLimit> TenantPlanFeatureLimits { get; set; } = new List<TenantPlanFeatureLimit>();
    }
}
