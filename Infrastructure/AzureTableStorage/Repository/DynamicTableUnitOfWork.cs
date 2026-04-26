using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities;

namespace CS.Infrastructure.AzureTableStorage.Repository
{
    public class DynamicTableUnitOfWork : IDynamicTableUnitOfWork
    {
        private readonly ITableRepositoryFactory _factory;

        public DynamicTableUnitOfWork(ITableRepositoryFactory factory)
        {
            _factory = factory;
        }

        public ITableRepository<T> For<T>() where T : class, ITableEntity, new()
            => _factory.GetRepository<T>();
    }
}
