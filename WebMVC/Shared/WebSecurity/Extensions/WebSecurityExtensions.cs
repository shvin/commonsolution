using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Configuration;
using CS.WebMVC.Shared.WebSecurity.Options;

namespace CS.WebMVC.Shared.WebSecurity.Extensions
{
    public static class WebSecurityExtensions
    {
        public static IServiceCollection AddWebSecurity(this IServiceCollection services, IConfiguration configuration)
        {
            var options = configuration
                .GetSection("Security")
                .Get<AuthenticationOptions>() ?? new AuthenticationOptions();

            services.Configure<CookiePolicyOptions>(opt =>
            {
                opt.CheckConsentNeeded = _ => false;
                opt.MinimumSameSitePolicy = SameSiteMode.None;
            });

            services.Configure<CookieAuthenticationOptions>(
                CookieAuthenticationDefaults.AuthenticationScheme,
                opt =>
                {
                    opt.Cookie.Name = options.CookieName;
                    opt.ExpireTimeSpan = TimeSpan.FromMinutes(options.ExpireMinutes);
                    opt.SlidingExpiration = options.SlidingExpiration;

                    opt.Cookie.HttpOnly = true;
                    opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    opt.Cookie.SameSite = SameSiteMode.Lax;
                });

            return services;
        }
    }
}
