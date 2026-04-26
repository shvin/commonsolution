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
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Graph.Models.ExternalConnectors;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using System.Security.Claims;
using DocumentFormat.OpenXml.Bibliography;
using Microsoft.AspNetCore.Authentication;
using CS.WebMVC.Shared.AuthNAzureAD.Helpers;

namespace CS.WebMVC.Shared.AuthNAzureAD.Extensions
{
    public static class AuthNServiceCollectionExtensions
    {
        public static IServiceCollection AddAzureADExtADAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            services
                .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
                .AddMicrosoftIdentityWebApp(options => 
                {
                    configuration.Bind("AzureAd", options);

                    // 🔥 CRITICAL FIX
            options.ResponseType = "code";

            // Optional but recommended
            options.SaveTokens = true;
                    
                    options.Events.OnTokenValidated = context =>
                    {
                        var identity = context.Principal?.Identity as ClaimsIdentity;

                        ClaimsNormalizer.Normalize(identity);

                        return Task.CompletedTask;
                    };
                });

            services.AddAuthorization();

            return services;
        }
    }
}
