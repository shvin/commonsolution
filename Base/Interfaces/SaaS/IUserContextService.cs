using CS.Base.Domain;
using CS.Base.Entities.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.SaaS
{
    public interface IUserContextService
    {
        Task<View_TenantUserPlan?> UserExistsAsync(AuthenticatedUserInfo user);
        Task<bool> IsExistingUserAsync(AuthenticatedUserInfo user);
    }
}
