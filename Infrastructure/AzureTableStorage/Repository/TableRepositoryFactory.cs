using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Repository
{
    public class TableRepositoryFactory : ITableRepositoryFactory
    {
        private readonly TableServiceClient _tableServiceClient;

        public TableRepositoryFactory(TableServiceClient tableServiceClient)
        {
            _tableServiceClient = tableServiceClient;
        }

        public ITableRepository<T> GetRepository<T>() where T : class, ITableEntity, new()
        {
            string tableName = typeof(T).Name.Replace("Entity", "") + "s";
            var tableClient = _tableServiceClient.GetTableClient(tableName);
            return new AzureTableRepository<T>(tableClient);
        }
    }
}
