using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WebShell.Options;
using WebShell.Services;

namespace WebShell.Extensions
{
    public static class WebShellServiceCollectionExtensions
    {
        public static IServiceCollection AddWebShell(
            this IServiceCollection services,
            Action<WebShellOptions>? configure = null)
        {
            if (configure != null)
                services.Configure(configure);

            services.AddScoped<IWebShellContext, WebShellContext>();

            return services;
        }
    }
}
