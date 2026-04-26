using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Account
{
    public interface IUserOnboardingState
    {
        Task<bool> IsOnboardedAsync(ClaimsPrincipal user);
    }
}
