using CS.Base.Enums;
using CS.Base.Entities.SaaS.Template;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities.Common;

namespace CS.Base.Entities.SaaS
{
    public class TenantPlan: BaseEntity
    {
        // Foreign Key to Tenant
        public int TenantId { get; set; }

        public PlanType Code { get; set; } = PlanType.Free;
        public string Description { get; set; } = default!;
        public bool IsActive { get; set; } = true;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        
        // Optional: Reference for traceability (but not used in logic)
        public int? TemplatePlanId { get; set; }
        public TemplatePlan? TemplatePlan { get; set; }


        // Navigation properties
        public Tenant Tenant { get; set; } = default!;
        public ICollection<TenantPlanFeature> TenantPlanFeatures { get; set; } = new List<TenantPlanFeature>();        
    }
}
