using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Services
{
    public class EntityService<T> : IEntityService<T> where T : BaseTableEntity, new()
    {
        private readonly ITableRepository<T> _repo;

        public EntityService(IDynamicTableUnitOfWork unitOfWork)
        {
            _repo = unitOfWork.For<T>();
        }

        /// <summary>
        /// ⚠️ LEGACY: Swaps parameters internally to match the old Repository signature.
        /// </summary>
        [Obsolete("Use GetByKeysAsync(partitionKey, rowKey) instead.")]
        public Task<T?> GetAsync(string tenantId, string rowKey)
            /*=> _repo.GetAsync(rowKey, tenantId);*/
            => _repo.GetByKeysAsync(partitionKey: tenantId, rowKey: rowKey);

        /// <summary>
        /// ✅ MODERN: The standard way to fetch any entity by its keys.
        /// Use this for WorkItems (ClientId, WorkId), Users (TenantId, UserId), etc.
        /// </summary>
        public Task<T?> GetByKeysAsync(string partitionKey, string rowKey)
            => _repo.GetByKeysAsync(partitionKey, rowKey);

        public Task<IEnumerable<T>> GetAllAsync(string tenantId)
            => _repo.GetAllAsync(tenantId);

        public Task<IEnumerable<T>> QueryAsync(string tenantId, Expression<Func<T, bool>> predicate)
            => _repo.QueryAsync(tenantId, predicate);

        // ✅ New method: tenant + predicate
        public async Task<T?> QuerySingleAsync(string tenantId, Expression<Func<T, bool>> predicate)
        {
            var results = await _repo.QueryAsync(tenantId, predicate);
            return results.FirstOrDefault();
        }

        public Task<IEnumerable<T>> QueryAsync(Expression<Func<T, bool>> predicate)
        => _repo.QueryAsync(predicate); // 🔥 Added non-tenant version

        // ✅ Optional: non-tenant version
        public async Task<T?> QuerySingleAsync(Expression<Func<T, bool>> predicate)
        {
            var results = await _repo.QueryAsync(predicate);
            return results.FirstOrDefault();
        }

        public async Task<UpsertResult<T>> UpsertAsync(T entity)
        {
            var response = await _repo.UpsertAsync(entity); // 🆕 modified to return Response
            var upsertResult = new UpsertResult<T>
            {
                Entity = entity,
                Response = response
            };
            return upsertResult;
        }
        public Task DeleteAsync(string tenantId, string rowKey)
            => _repo.DeleteAsync(rowKey, tenantId);

        public async Task<IEnumerable<T>> QueryAcrossTenantsAsync(
        Expression<Func<T, bool>> predicate)
        {
            /*if (!_tenantContext.IsAdmin)
                throw new SecurityException(
                    "Cross-tenant access requires admin privileges");*/

            /*return _repo.QueryAsync(predicate);*/
            var results = await _repo.QueryAsync(predicate);

            return results
                .OrderByDescending(e => e.Timestamp);
        }
        public async Task<T?> QuerySingleAcrossTenantsAsync(Expression<Func<T, bool>> predicate)
        {
            var results = await _repo.QueryAsync(predicate);
            return results.FirstOrDefault();
        }
    }
}
