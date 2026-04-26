using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Azure.SignalR;
using System.Security.Claims;
using SignalRClient.Helpers;
using SignalRClient.Services;

namespace SignalRClient
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services
            builder.Services.AddControllersWithViews();
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            builder.Services.AddSingleton<IUserContextService, UserContextService>();

            builder.Services.AddSignalR() // ✅ no options here
                .AddAzureSignalR(options =>
                {
                    options.ConnectionString = builder.Configuration["Azure:SignalRConnectionString"];
                });

            // Load Service Bus config
            var configuration = builder.Configuration;
            var serviceBusConnection = configuration["Azure:ServiceBusConnection"];
            var queueName = configuration["Azure:QueueName"];

            ServiceBusQueueHelper.Initialize(serviceBusConnection, queueName);

            var app = builder.Build();

            // Configure middleware
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseSession(); // ✅ Must be before endpoint mappings

            app.UseRouting();
            
            app.UseAuthorization();

            app.MapHub<SignalRHub>("/SignalRHub"); // Azure SignalR routing

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}