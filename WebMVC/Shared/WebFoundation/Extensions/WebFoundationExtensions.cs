using CS.Base.Interfaces.UserIdentity;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.Http.Entities;
using CS.Infrastructure.Http.Interfaces;
using CS.Infrastructure.Http.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UserIdentity.Helpers;

namespace CS.WebMVC.Shared.WebFoundation.Extensions
{
    public static class WebFoundationExtensions
    {
        public static IServiceCollection AddWebFoundation(this IServiceCollection services)
        {
            services.AddSingleton<IIdentityNormalizer, IdentityNormalizer>();

            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

            services.AddHttpContextAccessor(); // alternative modern syntax

            services.AddHttpClient();

            services.AddHttpClient<ICSHttpClient, CSHttpClient>();

            services.AddHttpClient<CSHttpClient>()
                .AddTypedClient<ICSHttpClient>((httpClient, sp) =>
                {
                    var logService = sp.GetRequiredService<IEntityService<HttpLogEntity>>();
                    var logger = sp.GetRequiredService<ILogger<CSHttpClient>>();
                    return new CSHttpClient(httpClient, logService, logger);
                });

            return services;
        }
    }
}
