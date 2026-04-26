using CS.Base.Interfaces.SaaS;
using CS.Services.SaaS.Interfaces;
using CS.Services.SaaS.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UserManagement.Interfaces;
using UserManagement.Services;

namespace SaaSCore.Extensions
{
    public static class SaaSCoreExtensions
    {
        public static IServiceCollection AddSaaSCore(this IServiceCollection services)
        {
            // User Services
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IUserContextService, UserContextService>();

            return services;
        }
    }
}
