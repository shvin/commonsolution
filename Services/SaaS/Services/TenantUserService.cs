using CS.Base.Interfaces.SaaS;
/*using CS.Infra.SQLServer;*/
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using CS.Services.SaaS.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class TenantUserService : ITenantUserService
    {
        private readonly IEntityService<TenantUserEntity> _tUserService;

        public TenantUserService(IEntityService<TenantUserEntity> tUserService)
        {
            _tUserService = tUserService;
        }

        public async Task<string?> GetSaaSTenantIdForUserAsync(string userId)
        {
            var users = await _tUserService.QueryAsync(u => u.AzureAdUserId == userId);

            var user = users.FirstOrDefault();

            return user.PartitionKey;
        }
    }
}
