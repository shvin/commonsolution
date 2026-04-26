using CS.Base.Domain;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;
using CS.Base.Interfaces.Payments;
using CS.Services.Billing.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Services
{
    public class TokenCreditService : ITokenCreditService
    {
        private readonly ITenantWalletService _walletService;
        private readonly ITenantBalanceService _balanceService;
        private readonly ITenantPaymentService _paymentService;
        //private readonly IPlanDefinitionService _planService;
        private readonly ILogger<TokenCreditService> _logger;

        public TokenCreditService(
            ITenantWalletService walletService,
            ITenantBalanceService balanceService,
            ITenantPaymentService paymentService,
            //IPlanDefinitionService planService,
            ILogger<TokenCreditService> logger)
        {
            _walletService = walletService;
            _balanceService = balanceService;
            _paymentService = paymentService;
            //_planService = planService;
            _logger = logger;
        }

        public async Task<TableServiceResult<TenantBalanceDto>> CreditTokensAsync(
            string tenantId,
            double amountInRupees,
            string paymentReference,
            string source = "Razorpay",
            CancellationToken ct = default)
        {
            _logger.LogInformation("💰 Crediting {Amount} INR for tenant {TenantId}", amountInRupees, tenantId);

            if (string.IsNullOrWhiteSpace(tenantId))
                return TableServiceResult<TenantBalanceDto>.Fail("Invalid tenant ID");

            if (amountInRupees <= 0)
                return TableServiceResult<TenantBalanceDto>.Fail("Amount must be greater than zero");

            _logger.LogInformation("💰 Starting token credit process for tenant {TenantId} | Source: {Source} | Amount: ₹{Amount}",
                tenantId, source, amountInRupees);

            try
            {
                // 1️⃣ Get conversion rate (e.g., ₹1 = 200 tokens)
                //var plan = await _planService.GetPlanAsync(tenantId, ct);
                var tokensPerRupee = 100;//plan.TokensPerINR; // Example field in PlanDefinitionEntity
                var tokensToCredit = (long)(amountInRupees * tokensPerRupee);

                _logger.LogInformation("🔢 Conversion rate: 1 INR = {TokensPerRupee} tokens | Crediting total {TokensToCredit} tokens",
                    tokensPerRupee, tokensToCredit);

                // 2️⃣ Update TenantWalletEntity (₹ balance)
                var walletResult = await _walletService.EnsureWalletAndAddFundsAsync(tenantId, amountInRupees);
                if (!walletResult.Success)
                {
                    _logger.LogError("Failed to update wallet: {Message}", walletResult.Message);
                    return TableServiceResult<TenantBalanceDto>.Fail(walletResult.Message);
                }

                // 3️⃣ Update TenantBalanceEntity (token balance)
                var balanceResult = await _balanceService.EnsureBalanceAndAddFundsAsync(tenantId, tokensToCredit, "", ct);
                if (!balanceResult.Success)
                {
                    _logger.LogError("Failed to update token balance: {Message}", balanceResult.Message);
                    return TableServiceResult<TenantBalanceDto>.Fail(balanceResult.Message);
                }

                // 4️⃣ Log payment or credit event
                await _paymentService.LogFreeCreditsPaymentsAsync(
                    tenantId,
                    appName: "LegalGENIE",
                    amount: (int)(amountInRupees * 100),
                    creditedTokens: (int)(amountInRupees * 100)
                );
                _logger.LogInformation("✅ Successfully credited {Tokens} tokens (worth ₹{Amount}) to tenant {TenantId}",
                    tokensToCredit, amountInRupees, tenantId);

                // 5️⃣ Map entity → DTO
                var dto = new TenantBalanceDto
                {
                    TokenBalance = balanceResult.Data.TokenBalance,
                    MonthTokensUsed = balanceResult.Data.MonthTokensUsed,
                    PlanCode = balanceResult.Data.PlanCode,
                    OverageEnabled = balanceResult.Data.OverageEnabled
                };

                return TableServiceResult<TenantBalanceDto>.Ok(dto, "Tokens credited successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Exception occurred while crediting tokens for tenant {TenantId}", tenantId);
                return TableServiceResult<TenantBalanceDto>.Fail("Unexpected error while crediting tokens");
            }
        }
    }
}
