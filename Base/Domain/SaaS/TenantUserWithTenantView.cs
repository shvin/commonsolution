using CS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.SaaS
{
    public class TenantUserWithTenantView
    {
        // User
        public string PublicId { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public UserType Type { get; set; }

        // Tenant
        public string TenantId { get; set; } = default!;
        public string TenantName { get; set; } = default!;
        public DateTime CreatedOn { get; set; }
        public string ProvisionedOn =>
        CreatedOn == default
            ? "-"
            : DateTime.SpecifyKind(CreatedOn, DateTimeKind.Utc)
                .ToString("MMM dd, yyyy", CultureInfo.InvariantCulture);
        public string PlanCode { get; set; } = default!;
        public bool TenantActive { get; set; }
    }
}
