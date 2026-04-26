using CS.Base.Domain.Billing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class BillingOverviewDto
    {
        public TenantWalletDto Wallet { get; set; } = new TenantWalletDto();
        public IEnumerable<TenantPaymentDto> Payments { get; set; } = new List<TenantPaymentDto>();
    }
}
