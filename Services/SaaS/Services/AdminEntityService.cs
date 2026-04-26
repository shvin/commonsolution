using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class AdminEntityService<T> : IAdminEntityService<T> where T : BaseTableEntity, new()
    {
        private readonly IEntityService<T> _entityService;

        public AdminEntityService(IEntityService<T> entityService)
        {
            _entityService = entityService;
        }

        public Task<IEnumerable<T>> QueryAcrossTenantsAsync(
            Expression<Func<T, bool>> predicate)
        {
            // uses your existing non-tenant query
            return _entityService.QueryAsync(predicate);
        }

        public Task<T?> QuerySingleAcrossTenantsAsync(Expression<Func<T, bool>> predicate)
        {
            throw new NotImplementedException();
        }
    }
}
