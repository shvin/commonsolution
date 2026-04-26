using CS.Base.Domain.SaaS;
using CS.Base.Domain.UserIdentity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.SaaS
{
    public interface IUserOnboardingService
    {
        Task<OnboardingResult?> IsUserOnboardedAsync(NormalizedIdentity identity);
        Task<OnboardingResult?> EnsureUserOnboardedAsync(NormalizedIdentity identity);
    }
}
