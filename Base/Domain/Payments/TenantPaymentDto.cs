using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class TenantPaymentDto
    {
        public string TenantId { get; set; } = string.Empty;
        public string CustomerId { get; set; } = string.Empty;
        public string AppName { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string Receipt { get; set; } = string.Empty;
        public int Amount { get; set; } // stored in paise
        public string Currency { get; set; } = "INR";
        public string Status { get; set; } = "created";
        public DateTime CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
    }
}
