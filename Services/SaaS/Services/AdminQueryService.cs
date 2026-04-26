using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.SaaS;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using CS.Services.SaaS.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class AdminQueryService : IAdminQueryService
    {
        private readonly IAdminEntityService<TenantUserEntity> _userAdminService;
        private readonly IAdminEntityService<TenantEntity> _tenantAdminService;

        public AdminQueryService(
            IAdminEntityService<TenantUserEntity> userAdminService,
            IAdminEntityService<TenantEntity> tenantAdminService)
        {
            _userAdminService = userAdminService;
            _tenantAdminService = tenantAdminService;
        }

        public async Task<IEnumerable<TenantUserWithTenantView>> GetUsersWithTenantAsync()
        {
            var tenants = await _tenantAdminService
                .QueryAcrossTenantsAsync(t => t.IsActive);

            var tenantLookup = tenants.ToDictionary(t => t.PartitionKey);

            var users = await _userAdminService
                .QueryAcrossTenantsAsync(u => true);

            return users
                .OrderByDescending(u => u.Timestamp)
                .Select(u =>
            {
                tenantLookup.TryGetValue(u.PartitionKey, out var tenant);

                return new TenantUserWithTenantView
                {
                    PublicId = u.PublicId,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Type = u.Type,

                    TenantId = tenant?.PartitionKey ?? "",
                    TenantName = tenant?.Name ?? "Unknown",
                    CreatedOn = tenant?.CreatedOn ?? DateTime.UtcNow,
                    //PlanCode = tenant?.PlanCode ?? "N/A",
                    TenantActive = tenant?.IsActive ?? false
                };
            });
        }
    }
}
