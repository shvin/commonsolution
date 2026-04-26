
using Azure.Data.Tables;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Repository;
using CS.Infrastructure.AzureTableStorage.Services;

namespace Razorpay
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // Access configuration
            var config = builder.Configuration;

            // Add services to the container.

            builder.Services.AddControllers();

            builder.Services.AddSingleton(new TableServiceClient(config["AzureStorageConnectionString"]));

            // ✅ Generic Azure Table Repository setup
            builder.Services.AddScoped<ITableRepositoryFactory, TableRepositoryFactory>();
            builder.Services.AddScoped<IDynamicTableUnitOfWork, DynamicTableUnitOfWork>();
            builder.Services.AddScoped(typeof(IEntityService<>), typeof(EntityService<>));

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
