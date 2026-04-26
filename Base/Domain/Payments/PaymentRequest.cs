using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class PaymentRequest
    {
        public string TenantId { get; set; } = string.Empty;
        public string AppName { get; set; } = string.Empty; // "ClaimsGENIE" or "LegalGENIE"
        public int Amount { get; set; } // in rupees
        public string AppKey { get; set; } = string.Empty; // optional if you pass key separately
    }
}
