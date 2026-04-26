using CS.Base.Common;
using CS.Base.Domain;
using CS.Base.Domain.SaaS;
using CS.Base.Entities.SaaS;
using System.Security.Claims;

namespace CS.Base.Interfaces.SaaS
{
    public interface IUserOnboardingStrategy
    {
        /*Task<bool> OnboardAsync(ClaimsPrincipal user, string? inviteToken);*/
        /*Task<SqlServiceResult<TenantCreationResult>> OnboardAsync(ClaimsPrincipal user, string? inviteToken);*/
        Task<TableServiceResult<TenantCreationResult>> OnboardAsync(AuthenticatedUserInfo userInfo, string? inviteToken);
        Task<View_TenantUserPlan> UserExistsAsync(AuthenticatedUserInfo userInfo);
        Task<bool> IsExistingUserAsync(AuthenticatedUserInfo user);
    }
}
