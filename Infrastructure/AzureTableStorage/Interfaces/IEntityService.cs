using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Interfaces
{
    public interface IEntityService<T> where T : BaseTableEntity
    {
        // The Old Version (Keep for backward compatibility)
        [Obsolete("Use GetByKeysAsync instead. This method swaps parameters internally.")]
        Task<T?> GetAsync(string tenantId, string rowKey);
        
        // The New "Correct" Standard
        Task<T?> GetByKeysAsync(string partitionKey, string rowKey);

        Task<IEnumerable<T>> GetAllAsync(string tenantId);
        Task<IEnumerable<T>> QueryAsync(string tenantId, Expression<Func<T, bool>> predicate);
        Task<T?> QuerySingleAsync(string tenantId, Expression<Func<T, bool>> predicate);
        Task<IEnumerable<T>> QueryAsync(Expression<Func<T, bool>> predicate); // 🔥 Added non-tenant version
        Task<T?> QuerySingleAsync(Expression<Func<T, bool>> predicate);
        Task<UpsertResult<T>> UpsertAsync(T entity);
        Task DeleteAsync(string tenantId, string rowKey);
        
        Task<IEnumerable<T>> QueryAcrossTenantsAsync(Expression<Func<T, bool>> predicate);
        Task<T?> QuerySingleAcrossTenantsAsync(Expression<Func<T, bool>> predicate);

    }
}
