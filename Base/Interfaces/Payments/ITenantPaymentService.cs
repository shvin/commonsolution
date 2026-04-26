using CS.Base.Domain;
using CS.Base.Domain.Payments;
using CS.Base.Domain.Billing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Payments
{
    public interface ITenantPaymentService
    {
        Task<PaymentOrderDto> CreateOrderAsync(string BuName, string tenantId, int amount, AuthenticatedUserInfo user);
        Task<PaymentVerificationResult> VerifyPaymentAsync(PaymentVerification payload, string secret);
        Task HandleWebhookAsync(string jsonBody, string signature, string secret);
        Task<IEnumerable<TenantPaymentDto>> ListTenantPaymentsAsync(string tenantId);
        Task UpdateWalletOnPaymentVerifiedAsync(string tenantId, double amount, string paymentId);
        Task<bool> DeductUsageAsync(string tenantId, double amount, string feature, string description, string refId);
        Task<TenantWalletDto> GetBalanceAsync(string tenantId);
        Task<BillingOverviewDto> GetBillingOverviewAsync(string tenantId);
        Task AddFreeCreditsAsync(string tenantId, string appName, int amount, string source = "System", string? notes = null);
        Task<Boolean> LogFreeCreditsPaymentsAsync(string tenantId, string appName, int amount, long creditedTokens, string source = "System", string? notes = null);
    }
}
