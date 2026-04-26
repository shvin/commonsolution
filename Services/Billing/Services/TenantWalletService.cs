using Azure;
using Azure.Data.Tables;
using CS.Base.Domain;
using CS.Base.Domain.Billing;
using CS.Base.Domain.Billing.Interfaces;
using CS.Billing.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Services
{
    public class TenantWalletService : ITenantWalletService
    {
        private readonly IEntityService<TenantWalletEntity> _walletEntityService;
        private readonly IEntityService<TenantWalletLedgerEntity> _walletLedgerEntityService;
        private readonly ILogger<TenantWalletService> _logger;
        public TenantWalletService(IEntityService<TenantWalletEntity> walletEntityService, ILogger<TenantWalletService> logger, IEntityService<TenantWalletLedgerEntity> walletLedgerEntityService)
        {
            _walletEntityService = walletEntityService;
            _walletLedgerEntityService = walletLedgerEntityService;
            _logger = logger;
        }
        public async Task<TableServiceResult<TenantWalletDto>> EnsureWalletAndAddFundsAsync(
            string tenantId, double amount, string createdBy = "system", CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(tenantId))
                return TableServiceResult<TenantWalletDto>.Fail("Invalid tenant ID");

            if (amount <= 0)
                return TableServiceResult<TenantWalletDto>.Fail("Amount must be greater than zero");

            try
            {
                // 1️⃣ Try to fetch existing wallet
                var wallets = await _walletEntityService.GetAllAsync(tenantId);
                var wallet = wallets.FirstOrDefault();

                // 2️⃣ If not found → create a new one
                if (wallet == null)
                {
                    _logger.LogInformation("🪙 Creating new wallet for tenant {TenantId}", tenantId);

                    wallet = new TenantWalletEntity(tenantId);
                }

                // 3️⃣ Add funds to wallet
                wallet.AddFunds(amount);
                wallet.UpdatedOn = DateTime.UtcNow;
                wallet.UpdatedBy = createdBy;

                // 4️⃣ Upsert to Azure Table
                await _walletEntityService.UpsertAsync(wallet);

                _logger.LogInformation("💰 Wallet ensured and credited {Amount} for tenant {TenantId}", amount, tenantId);

                // 5️⃣ Return DTO
                return TableServiceResult<TenantWalletDto>.Ok(MapToDto(wallet), "Wallet ensured and credited successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Failed to ensure wallet and add funds for tenant {TenantId}", tenantId);
                return TableServiceResult<TenantWalletDto>.Fail("Failed to ensure wallet and add funds");
            }
        }
        public async Task<TableServiceResult<TenantWalletDto>> GetAsync(string saaSTenantId, CancellationToken ct = default)
        {
            try
            {
                var entities = await _walletEntityService.GetAllAsync(saaSTenantId);
                var entity = entities.FirstOrDefault();

                if (entity is null)
                    return null;

                _logger.LogInformation("📥 Retrieved wallet for tenant {TenantId}", saaSTenantId);
                return TableServiceResult<TenantWalletDto>.Ok(MapToDto(entity));
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                _logger.LogWarning("⚠️ Wallet not found for tenant {TenantId}", saaSTenantId);
                return TableServiceResult<TenantWalletDto>.Fail("Wallet not found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error retrieving wallet for tenant {TenantId}", saaSTenantId);
                return TableServiceResult<TenantWalletDto>.Fail("Failed to retrieve wallet");
            }
        }
        public async Task<TableServiceResult<TenantWalletDto>> AddFundsAsync(string tenantId, double amount, CancellationToken ct = default)
        {
            if (amount <= 0)
                return TableServiceResult<TenantWalletDto>.Fail("Amount must be greater than zero");

            try
            {
                var wallets = await _walletEntityService.GetAllAsync(tenantId);
                var wallet = wallets.FirstOrDefault();

                if (wallet == null)
                    return TableServiceResult<TenantWalletDto>.Fail("Wallet not found");

                wallet.AddFunds(amount);
                await _walletEntityService.UpsertAsync(wallet);

                _logger.LogInformation("💰 Added {Amount} to wallet for tenant {TenantId}", amount, tenantId);
                return TableServiceResult<TenantWalletDto>.Ok(MapToDto(wallet), "Funds added successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Failed to add funds for tenant {TenantId}", tenantId);
                return TableServiceResult<TenantWalletDto>.Fail("Failed to add funds");
            }
        }
        public async Task<TableServiceResult<TenantWalletDto>> DeductFundsAsync(string tenantId, double amount, string reason, CancellationToken ct = default)
        {
            if (amount <= 0)
                return TableServiceResult<TenantWalletDto>.Fail("Amount must be greater than zero");

            try
            {
                var wallets = await _walletEntityService.GetAllAsync(tenantId);
                var wallet = wallets.FirstOrDefault();

                if (wallet == null)
                    return TableServiceResult<TenantWalletDto>.Fail("Wallet not found");

                if (wallet.CurrentBalance < amount)
                {
                    _logger.LogWarning("❌ Insufficient wallet balance for tenant {TenantId}", tenantId);
                    return TableServiceResult<TenantWalletDto>.Fail("Insufficient balance");
                }

                // 1️⃣ Append ledger entry (immutable)
                var ledger = new TenantWalletLedgerEntity(wallet.TenantId)
                {
                    WalletPublicId = wallet.PublicId,
                    Amount = -amount,
                    BalanceAfter = wallet.CurrentBalance - amount,

                    EntryType = "AI_USAGE",
                    Provider = "context.Provider",
                    ModelOrService = "context.ModelOrService",

                    ExecutionId = "context.WorkflowExecutionId",
                    EntityPublicId = "context.EntityPublicId",
                    CommandName = "context.CommandName"
                };

                await _walletLedgerEntityService.UpsertAsync(ledger);

                wallet.CurrentBalance = wallet.CurrentBalance - amount;

                await _walletEntityService.UpsertAsync(wallet);
                _logger.LogInformation("💸 Deducted {Amount} from wallet for tenant {TenantId} (Reason: {Reason})",
                    amount, tenantId, reason);

                return TableServiceResult<TenantWalletDto>.Ok(MapToDto(wallet), "Funds deducted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error deducting funds for tenant {TenantId}", tenantId);
                return TableServiceResult<TenantWalletDto>.Fail("Failed to deduct funds");
            }
        }
        public async Task<TenantWalletDto> GetBalanceAsync(string tenantId, CancellationToken ct = default)
        {
            var wallet = await GetAsync(tenantId, ct);
            if (wallet is not null && wallet.Data is not null)
                return new TenantWalletDto
                {
                    CurrentBalance = wallet.Data.CurrentBalance,
                    RazorpayCustomerId = wallet.Data.RazorpayCustomerId,
                    PublicId = wallet.Data.PublicId,
                    TotalAdded = wallet.Data.TotalAdded,
                    TotalSpent = wallet.Data.TotalSpent
                };
            return null;
        }
        /*public async Task<TableServiceResult<TenantWalletEntity>> ResetAsync(string tenantId, CancellationToken ct = default)
        {
            var walletResult = await GetAsync(tenantId, ct);
            if (walletResult.Data == null)
                return TableServiceResult<TenantWalletEntity>.Fail("Wallet not found");

            var wallet = walletResult.Data;
            wallet.CurrentBalance = 0;
            wallet.TotalAdded = 0;
            wallet.TotalSpent = 0;

            await _tableClient.UpsertEntityAsync(wallet, TableUpdateMode.Replace, ct);
            _logger.LogInformation("🔄 Reset wallet for tenant {TenantId}", tenantId);
            return TableServiceResult<TenantWalletEntity>.Ok(wallet);
        }*/
        public async Task<TableServiceResult<TenantWalletDto>> SetCustomerIdAsync(string saaSTenantId, string customerId, CancellationToken ct = default)
        {
            var entities = await _walletEntityService.GetAllAsync(saaSTenantId);
            var entity = entities.FirstOrDefault();

            if (entity == null)
                return TableServiceResult<TenantWalletDto>.Fail("Wallet not found");

            entity.RazorpayCustomerId = customerId;
            await _walletEntityService.UpsertAsync(entity);

            _logger.LogInformation("💰 Razorpay customer Id updated for tenant {TenantId}", saaSTenantId);
            return TableServiceResult<TenantWalletDto>.Ok(new TenantWalletDto
            {
                CurrentBalance = entity.CurrentBalance,
                RazorpayCustomerId = entity.RazorpayCustomerId,
                TotalAdded = entity.TotalAdded,
                TotalSpent = entity.TotalSpent
            });
        }
        private static TenantWalletDto MapToDto(TenantWalletEntity entity) => new()
        {
            CurrentBalance = entity.CurrentBalance,
            RazorpayCustomerId = entity.RazorpayCustomerId,
            TotalAdded = entity.TotalAdded,
            TotalSpent = entity.TotalSpent,
            PublicId = entity.PublicId
        };
    }
}
