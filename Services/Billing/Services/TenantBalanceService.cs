using Azure.Data.Tables;
using CS.Base.Domain;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;
using CS.Billing.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Billing.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Services
{
    public sealed class TenantBalanceService : ITenantBalanceService
    {
        private readonly IEntityService<TenantBalanceEntity> _tenantBalanceService;
        private readonly ILogger<TenantBalanceService> _logger;

        public TenantBalanceService(IEntityService<TenantBalanceEntity> tenantBalanceService, ILogger<TenantBalanceService> logger)
        {
            _tenantBalanceService = tenantBalanceService;
            _logger = logger;
        }

        public async Task<TableServiceResult<TenantBalanceDto>> GetAsync(string saaSTenantId, CancellationToken ct)
        {
            var allBalances = await _tenantBalanceService.GetAllAsync(saaSTenantId);
            var existingEntity = allBalances.Where(c => c.PartitionKey == saaSTenantId).FirstOrDefault();

            if (existingEntity is null)
                return TableServiceResult<TenantBalanceDto>.Fail(
                            "Tenant balance record not found", "NotFound");

            TenantBalanceDto dto = mapToDto(existingEntity);

            return TableServiceResult<TenantBalanceDto>.Ok(dto, "Found Tenant Balance", "Success");
        }

        public async Task<TableServiceResult<TenantBalanceDto>> DeductTokensAsync(string saaSTenantId, int actualTokens, CancellationToken ct)
        {
            var allEntities = await _tenantBalanceService.GetAllAsync(saaSTenantId);
            var existingEntity = allEntities.Where(c => c.PartitionKey == saaSTenantId).FirstOrDefault();

            if (existingEntity is null)
                return TableServiceResult<TenantBalanceDto>.Fail(
                            "Tenant balance record not found", "NotFound");

            existingEntity.TokenBalance -= actualTokens;
            existingEntity.MonthTokensUsed += actualTokens;
            existingEntity.UpdatedOn = DateTime.UtcNow;
            existingEntity.UpdatedBy = "system";

            await _tenantBalanceService.UpsertAsync(existingEntity);

            TenantBalanceDto dto = mapToDto(existingEntity);

            return TableServiceResult<TenantBalanceDto>.Ok(dto, "Token deduction successful", "Success");
        }
        public async Task<TableServiceResult<TenantBalanceDto>> DeductTokensAsync(string saaSTenantId, int actualTokens)
        {
            var allEntities = await _tenantBalanceService.GetAllAsync(saaSTenantId);
            var existingEntity = allEntities.Where(c => c.PartitionKey == saaSTenantId).FirstOrDefault();

            if (existingEntity is null)
                return TableServiceResult<TenantBalanceDto>.Fail(
                            "Tenant balance record not found", "NotFound");

            existingEntity.TokenBalance -= actualTokens;
            existingEntity.MonthTokensUsed += actualTokens;
            existingEntity.UpdatedOn = DateTime.UtcNow;
            existingEntity.UpdatedBy = "system";

            await _tenantBalanceService.UpsertAsync(existingEntity);

            TenantBalanceDto dto = mapToDto(existingEntity);

            return TableServiceResult<TenantBalanceDto>.Ok(dto, "Token deduction successful", "Success");
        }
        public async Task<TableServiceResult<TenantBalanceDto>> EnsureBalanceAndAddFundsAsync(string tenantId, long tokens, string reason, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(tenantId))
                return TableServiceResult<TenantBalanceDto>.Fail("Invalid tenant ID");

            if (tokens <= 0)
                return TableServiceResult<TenantBalanceDto>.Fail("Tokens must be greater than zero");

            try
            {
                var allBalances = await _tenantBalanceService.GetAllAsync(tenantId);
                var existingEntity = allBalances.FirstOrDefault();

                // 2️⃣ If not found → create a new one
                if (existingEntity == null)
                {
                    _logger.LogInformation("🪙 Creating new balance for tenant {TenantId}", tenantId);

                    existingEntity = TenantBalanceEntity.CreateNew(tenantId, "System");
                }
                
                existingEntity.TokenBalance += tokens;
                existingEntity.UpdatedOn = DateTime.UtcNow;
                    
                await _tenantBalanceService.UpsertAsync(existingEntity);
                
                _logger.LogInformation("💰 Credited {Tokens} tokens for tenant {TenantId}", tokens, tenantId);

                // 5️⃣ Return DTO
                return TableServiceResult<TenantBalanceDto>.Ok(mapToDto(existingEntity), "Tokens credited");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Failed to ensure wallet and add funds for tenant {TenantId}", tenantId);
                return TableServiceResult<TenantBalanceDto>.Fail("Failed to add balance to tenant");
            }
        }
        public async Task<TableServiceResult<TenantBalanceDto>> CreditTokensAsync(string saaSTenantId, long tokens, string reason, CancellationToken ct)
        {
            var allBalances = await _tenantBalanceService.GetAllAsync(saaSTenantId);
            var existingEntity = allBalances.Where(c => c.PartitionKey == saaSTenantId).FirstOrDefault();

            if (existingEntity is null)
                return TableServiceResult<TenantBalanceDto>.Fail(
                            "Tenant balance record not found", "NotFound");

            existingEntity.TokenBalance += tokens;
            existingEntity.UpdatedOn = DateTime.UtcNow;

            await _tenantBalanceService.UpsertAsync(existingEntity);

            TenantBalanceDto dto = mapToDto(existingEntity);

            return TableServiceResult<TenantBalanceDto>.Ok(dto, "Tokens credited", "Success");
        }
        public async Task<(bool softWarn, bool hardStop)> GetThresholdStatusAsync(string saaSTenantId, long addTokens, CancellationToken ct)
        {
            var allBalances = await _tenantBalanceService.GetAllAsync(saaSTenantId);
            var existingEntity = allBalances.Where(c => c.PartitionKey == saaSTenantId).FirstOrDefault();

            if (existingEntity is null)
                return (true, true);

            long after = existingEntity.TokenBalance - addTokens;
            bool softWarn = existingEntity.TokenBalance <= existingEntity.SoftWarnThresholdTokens || after <= existingEntity.SoftWarnThresholdTokens;
            bool hardStop = !existingEntity.OverageEnabled && after < 0;

            return (softWarn, hardStop);
        }
        private TenantBalanceDto mapToDto(TenantBalanceEntity entity)
        {
            return new TenantBalanceDto
            {
                HardStopThresholdTokens = entity.HardStopThresholdTokens,
                MonthTokensUsed = entity.MonthTokensUsed,
                OverageEnabled = entity.OverageEnabled,
                SoftWarnThresholdTokens = entity.SoftWarnThresholdTokens,
                TokenBalance = entity.TokenBalance
            };
        }
    }
}
