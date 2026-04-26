using CS.Base.Entities.Common;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS
{
    public class Tenant : BaseEntity
    {
        public string PublicId { get; set; }
        public string Name { get; set; } = "Personal";
        public TenantType Type { get; set; } = TenantType.Free;
        public TenantCategory Category { get; set; } = TenantCategory.Standard;
        public string Description { get; set; }
        public string? Domain { get; set; } // e.g., tenantA.com
        public string? AzureAdTenantId { get; set; } // External ID Tenant ID (if required)
        public string? ClientId { get; set; } // OAuth Client ID for S2S Authentication
        public bool IsActive { get; set; } = true;
        public bool IsDemo { get; set; } = true;

        // Navigation Property
        public ICollection<TenantUser> TenantUsers { get; set; } = new List<TenantUser>();
        public ICollection<TenantPlan> TenantPlans { get; set; } = new List<TenantPlan>();
        public ICollection<TenantBusinessUnit> TenantBusinessUnits { get; set; } = new List<TenantBusinessUnit>();
    }
}
