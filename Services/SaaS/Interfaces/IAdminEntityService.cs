using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Interfaces
{
    public interface IAdminEntityService<T> where T : BaseTableEntity
    {
        Task<IEnumerable<T>> QueryAcrossTenantsAsync(Expression<Func<T, bool>> predicate);

        Task<T?> QuerySingleAcrossTenantsAsync(Expression<Func<T, bool>> predicate);
    }
}
