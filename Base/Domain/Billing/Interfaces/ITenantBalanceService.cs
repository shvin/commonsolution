using CS.Base.Domain.Billing.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface ITenantBalanceService
    {
        Task<TableServiceResult<TenantBalanceDto>> GetAsync(string tenantId, CancellationToken ct);
        //Task EnsureSufficientBalanceOrThrowAsync(string tenantId, long estimatedTokens, bool allowOverage, CancellationToken ct);
        Task<TableServiceResult<TenantBalanceDto>> DeductTokensAsync(string tenantId, int actualTokens, CancellationToken ct); // can go negative if overage enabled
        Task<TableServiceResult<TenantBalanceDto>> DeductTokensAsync(string tenantId, int actualTokens);
        Task<TableServiceResult<TenantBalanceDto>> CreditTokensAsync(string tenantId, long tokens, string reason, CancellationToken ct);
        Task<TableServiceResult<TenantBalanceDto>> EnsureBalanceAndAddFundsAsync(string tenantId, long tokens, string reason, CancellationToken ct);
        Task<(bool softWarn, bool hardStop)> GetThresholdStatusAsync(string tenantId, long afterThisManyTokens, CancellationToken ct);
    }
}
