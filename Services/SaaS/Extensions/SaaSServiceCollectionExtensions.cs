using CS.Base.Interfaces.SaaS;
using CS.Services.SaaS.Helpers;
using CS.Services.SaaS.Services;
using CS.Base.Interfaces.SaaS;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
/*using UserManagement.Interfaces;
using UserManagement.Services;*/

namespace CS.Services.SaaS.Extensions
{
    public static class SaaSServiceCollectionExtensions
    {
        public static IServiceCollection AddSaaSCore(this IServiceCollection services)
        {
            // User Services
            //services.AddScoped<IUserService, UserService>();
            services.AddScoped<IUserContextService, UserContextService>();

            // Tenant Services
            services.AddScoped<ITenantService, TenantService>();
            services.AddScoped<ITenantUserService, TenantUserService>();
            services.AddScoped<ITenantContext, TenantContext>();

            // Onboarding Services
            services.AddScoped<IUserOnboardingStrategyResolver, UserOnboardingStrategyResolver>();
            services.AddScoped<FreeUserOnboardingStrategy>();
            services.AddScoped<IUserOnboardingService, UserOnboardingService>();

            // Usage Services
            services.AddScoped<IFeatureUsageService, FeatureUsageService>();

            return services;
        }
    }
}
