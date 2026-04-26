using Azure;
using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Interfaces
{
    public interface ITableRepository<T> where T : class, ITableEntity, new()
    {
        // The Old Version (Keep for backward compatibility)
        [Obsolete("Use GetByKeysAsync instead. This method swaps parameters internally.")]
        Task<T?> GetAsync(string rowKey, string tenantId);
        
        // The New "Correct" Standard
        Task<T?> GetByKeysAsync(string partitionKey, string rowKey);
        
        Task<IEnumerable<T>> GetAllAsync(string tenantId);
        Task<IEnumerable<T>> QueryAsync(string tenantId, Expression<Func<T, bool>> predicate);
        Task<IEnumerable<T>> QueryAsync(Expression<Func<T, bool>> predicate); // 🔥 Added non-tenant version
        
        /*Task UpsertAsync(T entity);*/
        Task<Response> UpsertAsync(T entity);

        Task DeleteAsync(string rowKey, string tenantId);
    }
}
