using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.SaaS
{
    public interface ITenantContext
    {
        string? GetTenantId();
        string? GetTenantId(ClaimsPrincipal user);
    }
}
