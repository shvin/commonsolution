using CS.Base.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using CS.WebMVC.Shared.AuthNCore.Models;
using Auth0.AspNetCore.Authentication;

namespace CS.WebMVC.Shared.AuthNAuth0.Extensions
{
    public static class AuthNServiceCollectionExtensions
    {
        public static IServiceCollection AddAuth0Authentication(this IServiceCollection services, IConfiguration configuration, Action<AuthOptions>? configure = null)
        {
            // Auth0 Settings Binding
            services.Configure<Auth0Settings>(configuration.GetSection("Auth0"));

            services.AddAuth0Integration(configuration);

            services.AddAuthorization();

            return services;
        }

        private static IServiceCollection AddAuth0Integration(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuth0WebAppAuthentication(options =>
            {
                options.Domain = configuration["Auth0:Domain"];
                options.ClientId = configuration["Auth0:ClientId"];
            });

            return services;
        }
    }
}
