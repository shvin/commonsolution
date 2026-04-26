using CS.Base.Interfaces.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Security.Middleware.Helpers
{
    public class TenantContext : ITenantAccessContext
    {
        public string TenantPublicId { get; private set; }
        public string TenantUserPublicId { get; private set; }
        public string TenantUserRoleId { get; private set; }
        public string TenantUserEmail { get; private set; }

        public void Set(string tenantPublicId, string tenantUserPublicId, string tenantUserRoleId, string tenantUserEmail)
        {
            TenantPublicId = tenantPublicId;
            TenantUserPublicId = tenantUserPublicId;
            TenantUserRoleId = tenantUserRoleId;
            TenantUserEmail = tenantUserEmail;
        }
    }
}
