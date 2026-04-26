using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface ITenantWalletService
    {
        Task<TableServiceResult<TenantWalletDto>> EnsureWalletAndAddFundsAsync(string tenantId, double amount, string createdBy = "system", CancellationToken ct = default);
        Task<TableServiceResult<TenantWalletDto>> GetAsync(string tenantId, CancellationToken ct = default);
        Task<TableServiceResult<TenantWalletDto>> AddFundsAsync(string tenantId, double amount, CancellationToken ct = default);
        Task<TableServiceResult<TenantWalletDto>> DeductFundsAsync(string tenantId, double amount, string reason, CancellationToken ct = default);
        Task<TenantWalletDto> GetBalanceAsync(string tenantId, CancellationToken ct = default);
        //Task<TableServiceResult<TenantWalletDto>> ResetAsync(string tenantId, CancellationToken ct = default);
        Task<TableServiceResult<TenantWalletDto>> SetCustomerIdAsync(string tenantId, string customerId, CancellationToken ct = default);
    }

}
