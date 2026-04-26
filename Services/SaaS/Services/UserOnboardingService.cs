using CS.Base.Domain.SaaS;
using CS.Base.Domain.UserIdentity;
using CS.Base.Enums;
using CS.Base.Interfaces.SaaS;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class UserOnboardingService : IUserOnboardingService
    {
        private readonly ILogger<UserOnboardingService> _logger;
        private readonly IEntityService<UserLookupEntity> _userLookupService;
        private readonly ITenantService _tenantService;
        public UserOnboardingService(
            ILogger<UserOnboardingService> logger
            , IEntityService<UserLookupEntity> userLookupService
            , ITenantService tenantService)
        {
            _logger = logger;
            _userLookupService = userLookupService;
            _tenantService = tenantService;
        }
        public async Task<OnboardingResult?> IsUserOnboardedAsync(NormalizedIdentity identity)
        {
            // 1. Try to find the user in the Lookup Table (Fastest Point Lookup)
            var lookup = await _userLookupService.GetByKeysAsync(identity.ExternalUserId, identity.Provider);

            if (lookup != null)
            {
                // Existing user: Return their internal IDs
                return new OnboardingResult(lookup.InternalTenantId, lookup.InternalUserId, isNew: false);
            }

            return null;
        }

        public async Task<OnboardingResult?> EnsureUserOnboardedAsync(NormalizedIdentity identity)
        {
            // 1. Try to find the user in the Lookup Table (Fastest Point Lookup)
            var lookup = await _userLookupService.GetByKeysAsync(identity.ExternalUserId, identity.Provider);

            if (lookup != null)
            {
                // Existing user: Return their internal IDs
                return new OnboardingResult(lookup.InternalTenantId, lookup.InternalUserId, isNew: false);
            }

            // 2. User not found: Start Onboarding
            var result  = await _tenantService.CreateFreeTenantAsync(identity, new CancellationToken());


            return new OnboardingResult(result.Data.TenantId, result.Data.UserId, isNew: true);
        }
    }
}
