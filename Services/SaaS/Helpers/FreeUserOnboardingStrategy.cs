using CS.Base.Common;
using CS.Base.Domain;
using CS.Base.Domain.SaaS;
using CS.Base.Entities.SaaS;
using CS.Base.Interfaces.SaaS;
using CS.Services.SaaS.Interfaces;
using System.Security.Claims;

namespace CS.Services.SaaS.Helpers
{
    public class FreeUserOnboardingStrategy : IUserOnboardingStrategy
    {
        private readonly IUserContextService _userContext;
        private readonly ITenantService _tenantService;
        /*private readonly IAuditLogger _audit;*/

        public FreeUserOnboardingStrategy(IUserContextService userContext, ITenantService tenantService/*, IAuditLogger audit*/)
        {
            _tenantService = tenantService;
            /*_audit = audit;*/
            _userContext = userContext;
        }

        public async Task<View_TenantUserPlan> UserExistsAsync(AuthenticatedUserInfo userInfo)
        {
            View_TenantUserPlan plan = await _userContext.UserExistsAsync(userInfo);

            return plan;
        }

        public async Task<bool> IsExistingUserAsync(AuthenticatedUserInfo userInfo)
        {
            if (string.IsNullOrEmpty(userInfo.TenantId)) return false;

            bool exitingUser = await _userContext.IsExistingUserAsync(userInfo);

            return exitingUser;
        }
        public async Task<TableServiceResult<TenantCreationResult>> OnboardAsync(AuthenticatedUserInfo userInfo, string? _)
        {
            var tid = userInfo.TenantId;
            var sub = userInfo.UserId;
            var email = userInfo.Email;

            if (string.IsNullOrEmpty(tid) || string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(email))
                /*return false; *//*Redirect("/login?error=unauthorized");*/
                return TableServiceResult<TenantCreationResult>.Fail("Missing required claims (sub, tid, or email).", "InvalidClaims");

            var result = await _tenantService.CreateFreeTenantAsync(
                tid,
                sub,
                tenantDto: new TenantDTO { Description = email, AdminUser = new TenantUserDTO { Email = email } });

            return result;
        }
    }
}
