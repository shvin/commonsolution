using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing
{
    public class TenantWalletDto
    {
        public string PublicId { get; set; }
        public string RazorpayCustomerId { get; set; } = string.Empty;
        public double CurrentBalance { get; set; }
        public double TotalAdded { get; set; }
        public double TotalSpent { get; set; }
    }
}
