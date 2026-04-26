using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Interfaces.SaaS;
using CS.Billing.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Billing.Extensions
{
    public static class BillingServiceCollectionExtensions
    {
        public static IServiceCollection AddBilling(this IServiceCollection services)
        {
            services.AddScoped<ITenantWalletService, TenantWalletService>();
            services.AddScoped<ITenantBalanceService, TenantBalanceService>();
            services.AddScoped<ITokenCreditService, TokenCreditService>();

            return services;
        }
    }
}
