using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class WalletBalanceDto
    {
        public string TenantId { get; set; }
        public double CurrentBalance { get; set; }
        public double TotalAdded { get; set; }
        public double TotalSpent { get; set; }
    }
}
