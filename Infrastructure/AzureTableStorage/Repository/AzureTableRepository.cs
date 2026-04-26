using Azure.Data.Tables;
using Azure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using CS.Infrastructure.AzureTableStorage.Extensions;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Entities;

namespace CS.Infrastructure.AzureTableStorage.Repository
{
    public class AzureTableRepository<T> : ITableRepository<T> where T : class, ITableEntity, new()
    {
        private readonly TableClient _tableClient;

        public AzureTableRepository(TableClient tableClient)
        {
            _tableClient = tableClient;
            _tableClient.CreateIfNotExists();
        }

        // ⚠️ THE OLD VERSION: Stays as-is to prevent breaking changes
        [Obsolete("Use GetByKeysAsync instead.")]
        public async Task<T?> GetAsync(string rowKey, string tenantId)
        {
            try
            {
                var response = await _tableClient.GetEntityAsync<T>(tenantId, rowKey);
                return response.Value;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }

        // ✅ THE NEW STANDARD: Correct order, correct names
        public async Task<T?> GetByKeysAsync(string partitionKey, string rowKey)
        {
            try
            {
                var response = await _tableClient.GetEntityAsync<T>(partitionKey, rowKey);
                return response.Value;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                return null;
            }
        }

        public async Task<IEnumerable<T>> GetAllAsync(string tenantId)
        {
            var filter = TableClient.CreateQueryFilter<T>(e => e.PartitionKey == tenantId);
            return await _tableClient.QueryAsync<T>(filter).ToListAsync();
        }

        public async Task<IEnumerable<T>> QueryAsync(string tenantId, Expression<Func<T, bool>> predicate)
        {
            var filter = TableClient.CreateQueryFilter<T>(e => e.PartitionKey == tenantId);
            var result = await _tableClient.QueryAsync<T>(filter).ToListAsync();
            return result.Where(predicate.Compile());
        }

        public async Task<IEnumerable<T>> QueryAsync(Expression<Func<T, bool>> predicate)
        {
            // Fetch all rows in the table
            var result = await _tableClient.QueryAsync<T>().ToListAsync();

            // Apply the predicate filter in-memory
            return result.Where(predicate.Compile());
        }

        /*public Task UpsertAsync(T entity)
            => _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);*/
        public Task<Response> UpsertAsync(T entity) 
            => _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);

        public Task DeleteAsync(string rowKey, string tenantId)
            => _tableClient.DeleteEntityAsync(tenantId, rowKey);
    }
}
