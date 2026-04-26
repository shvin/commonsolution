using CS.Base.Domain.Billing.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface ITokenCreditService
    {
        Task<TableServiceResult<TenantBalanceDto>> CreditTokensAsync(
            string saasTenantId,
            double amountInRupees,
            string paymentReference,
            string source = "Razorpay",
            CancellationToken ct = default);
    }
}
