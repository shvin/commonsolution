using CS.Base.Interfaces.SaaS;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Helpers
{
    public class TenantContext : ITenantContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TenantContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        // MVC / HTTP usage
        public string? GetTenantId()
        {
            return _httpContextAccessor.HttpContext?.User
                .FindFirst("tenant_id")?.Value;
        }

        // SignalR / non-HTTP usage
        public string? GetTenantId(ClaimsPrincipal user)
        {
            return user?.FindFirst("tenant_id")?.Value;
        }
    }
}
