using System.Security.Claims;

namespace ClaimsCoPilot.Helpers
{
    public interface ITenantValidator
    {
        Task<bool> IsValidTenantAsync(string tenantId, ClaimsPrincipal user);
    }
}
