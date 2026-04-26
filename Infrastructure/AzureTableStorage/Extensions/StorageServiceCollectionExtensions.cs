using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Repository;
using CS.Infrastructure.AzureTableStorage.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Extensions
{
    public static class StorageServiceCollectionExtensions
    {
        public static IServiceCollection AddAzureTableStorage(this IServiceCollection services, IConfiguration configuration)
        {
            // 1️⃣ Core Azure SDK client
            services.AddSingleton(sp =>
            {
                var connectionString = configuration["AzureStorageConnectionString"];
                return new TableServiceClient(connectionString);
            });

            // 2️⃣ Repository layer
            services.AddScoped<ITableRepositoryFactory, TableRepositoryFactory>();
            services.AddScoped<IDynamicTableUnitOfWork, DynamicTableUnitOfWork>();

            // 3️⃣ Generic entity service
            services.AddScoped(typeof(IEntityService<>), typeof(EntityService<>));

            return services;
        }
    }
}
