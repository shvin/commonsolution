using CoPilotAdmin.Helpers;
using CS.Base.Helpers.Azure;
using CS.WebMVC.Shared.UI.Helpers;
using CS.WebMVC.Shared.UI.Models;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using CS.WebMVC.Shared.Services.DependencyInjection;
using CS.Base.Interfaces.Storage;
using CS.Infra.AzureStorage.Services;
using CS.WebMVC.Shared.Services.Hubs;

namespace CoPilotAdmin
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var env = builder.Environment.EnvironmentName;

            // Access configuration
            var config = builder.Configuration;
            /*builder.Configuration
                .AddJsonFile("appsettings.shared.json", optional: false)
                .AddJsonFile($"appsettings.{env}.json", optional: true);*/

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = "DefaultEndpointsProtocol=https;AccountName=tvnlabs;AccountKey=m4TEMrivy9AbDqj5kRM/PEVnEGCSMxyhQHEalK1ttoV2hRQt4Wfz18xbYQfN+4VfrynCshlyJ4nU+AStB+FcJQ==;EndpointSuffix=core.windows.net",
                        ContainerName = "config",
                        BlobName = $"appsettings.shared.json"
                    });

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = "DefaultEndpointsProtocol=https;AccountName=tvnlabs;AccountKey=m4TEMrivy9AbDqj5kRM/PEVnEGCSMxyhQHEalK1ttoV2hRQt4Wfz18xbYQfN+4VfrynCshlyJ4nU+AStB+FcJQ==;EndpointSuffix=core.windows.net",
                        ContainerName = "config",
                        BlobName = $"appsettings.{env}.json"
                    });

            ((IConfigurationBuilder)builder.Configuration)
                    .Add(new AzureBlobConfigurationSource
                    {
                        ConnectionString = "DefaultEndpointsProtocol=https;AccountName=tvnlabs;AccountKey=m4TEMrivy9AbDqj5kRM/PEVnEGCSMxyhQHEalK1ttoV2hRQt4Wfz18xbYQfN+4VfrynCshlyJ4nU+AStB+FcJQ==;EndpointSuffix=core.windows.net",
                        ContainerName = "config",
                        BlobName = $"appsettings.worker.shared.cloudservices.json"
                    });

            // Add services to the container.

            builder.Services.AddScoped<SidebarMenuFactory>();

            builder.Services
            .AddControllersWithViews(o =>
            {
                o.Filters.Add<SidebarMenuFilter>();
                o.Filters.Add<AppLayoutFilter>();
            })
            .AddApplicationPart(typeof(CS.WebMVC.Shared.UI.AssemblyMarker).Assembly);

            //builder.Services.AddNewtonsoftJson();

            builder.Services.AddWebMvcCommonServices(builder.Configuration);

            builder.Logging.AddConsole();
            builder.Logging.SetMinimumLevel(LogLevel.Debug);

            builder.Services.AddSingleton<IStorageService, BlobStorageService>(provider =>
            {
                var logger = provider.GetRequiredService<ILogger<BlobStorageService>>();
                return new BlobStorageService(
                    config["Azure:Blob:ConnectionString"],
                    config["Azure:Blob:ContainerName"],
                    logger
                );
            });

            builder.WebHost.UseSetting("dotnetRunMessages", "false");

            builder.Services.AddSingleton<SidebarMenuConfig>(sp =>
            {
                var env = sp.GetRequiredService<IWebHostEnvironment>();

                var path = Path.Combine(
                    env.ContentRootPath,
                    "Config",
                    "sidebarmenu.json");

                var json = File.ReadAllText(path);

                return JsonSerializer.Deserialize<SidebarMenuConfig>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true   // 🔥 THIS IS THE FIX
                    })!;
            });

            builder.WebHost.UseStaticWebAssets();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapHub<ChatHub>("/chathub");

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapDefaultControllerRoute();

            app.Run();
        }
    }
}
