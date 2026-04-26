using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.UserIdentity
{
    public class NormalizedIdentity
    {
        public string Provider { get; set; }

        public string ExternalUserId { get; set; }

        public string Email { get; set; }

        public string Name { get; set; }

        public string TenantId { get; set; }

        /// <summary>Internal tenant ID resolved by TenantIdEnrichmentMiddleware.</summary>
        public string InternalTenantId { get; set; }

        /// <summary>Internal user ID resolved by TenantIdEnrichmentMiddleware.</summary>
        public string InternalUserId { get; set; }

        public bool TermsAccepted { get; set; }

        public ClaimsPrincipal Principal { get; set; }
    }
}
