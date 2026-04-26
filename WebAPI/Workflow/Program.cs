using Azure.Data.Tables;
using Azure.Messaging.ServiceBus;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureStorage.Services;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Repository;
using CS.Infrastructure.AzureTableStorage.Services;
using CS.Services.Workflow;
using CS.Services.Workflow.Implementations;
using IWorkflowAuditService = CS.Base.Interfaces.Workflow.IWorkflowAuditService;

namespace Workflow
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>(); // 🔑 get from provider
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();

                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });
            builder.Services.AddSingleton(new ServiceBusClient(builder.Configuration["ServiceBus:ConnectionString"]));
            // Register workflow-related services
            builder.Services.AddSingleton(
                new TableServiceClient(
                    builder.Configuration["AzureStorageConnectionString"]));

            // ✅ Generic Azure Table Repository setup
            builder.Services.AddScoped<ITableRepositoryFactory, TableRepositoryFactory>();
            builder.Services.AddScoped<IDynamicTableUnitOfWork, DynamicTableUnitOfWork>();
            builder.Services.AddScoped(typeof(IEntityService<>), typeof(EntityService<>));

            builder.Services.AddScoped<IWorkflowAuditService, WorkflowAuditService>();

            builder.Services.AddScoped<IWorkflowExecutionReader, WorkflowExecutionReader>();

            /*// Add CORS policy
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins(
                        "https://localhost:7094",
                        "https://claimscopilot-dta.azurewebsites.net")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });*/

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            // Use CORS before endpoints
            app.UseCors("AllowFrontend");

            app.MapControllers();

            app.Run();
        }
    }
}
