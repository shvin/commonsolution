using CS.Base.Domain;
using CS.Base.Entities.SaaS;
using CS.Base.Interfaces.SaaS;
/*using CS.Infra.SQLServer;*/
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using CS.Services.SaaS.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class UserContextService : IUserContextService
    {
        private readonly IEntityService<TenantEntity> _tenantService;
        private readonly IEntityService<TenantUserEntity> _tUserService;

        public UserContextService(IEntityService<TenantEntity> tenantService, IEntityService<TenantUserEntity> tUserService)
        {
            _tenantService = tenantService;
            _tUserService = tUserService;
        }

        public async Task<View_TenantUserPlan?> UserExistsAsync(AuthenticatedUserInfo userInfo)
        {
            if (string.IsNullOrEmpty(userInfo.TenantId)) return null;

            var tUsers = await _tUserService.QueryAsync(tu => tu.AzureAdUserId == userInfo.UserId);
            var tExistingUser = tUsers.FirstOrDefault();
                
            if (tExistingUser is null) return null;

            var tTenants = await _tenantService.QueryAsync(
                tExistingUser.PartitionKey, 
                t => t.AzureAdTenantId == userInfo.TenantId);
            var tTenant = tTenants.FirstOrDefault();

            if (tTenant is null) return null;
            
            return new View_TenantUserPlan
            {
                Email = tExistingUser.Email,
                AzureAdUserId = tExistingUser.AzureAdUserId,
                Plan = "",
                TenantPublicId = tExistingUser.PartitionKey
            };
            

            return null;
        }
        public async Task<bool> IsExistingUserAsync(AuthenticatedUserInfo userInfo)
        {
            if (string.IsNullOrEmpty(userInfo.TenantId)) return false;

            var tUsers = await _tUserService.QueryAsync(tu => tu.AzureAdUserId == userInfo.UserId);
            var tExistingUser = tUsers.FirstOrDefault();

            if (tExistingUser is null) return false;

            return true;
        }
    }
}
