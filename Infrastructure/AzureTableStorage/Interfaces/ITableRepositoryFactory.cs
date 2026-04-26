using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Interfaces
{
    public interface ITableRepositoryFactory
    {
        ITableRepository<T> GetRepository<T>() where T : class, ITableEntity, new();
    }
}
