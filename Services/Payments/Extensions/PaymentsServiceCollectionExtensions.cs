using CS.Base.Interfaces.Payments;
using CS.Base.Interfaces.SaaS;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payments.Services;
using Razorpay.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Payments.Extensions
{
    public static class PaymentsServiceCollectionExtensions
    {
        public static IServiceCollection AddPayments(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<ITenantPaymentService, TenantPaymentService>();
            services.AddScoped(sp =>
            {
                return new RazorpayClient(
                    configuration["Razorpay:key"],
                    configuration["Razorpay:secret"]);
            });

            return services;
        }
    }
}
