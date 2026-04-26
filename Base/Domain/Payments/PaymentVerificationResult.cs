using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class PaymentVerificationResult
    {
        public string Status { get; set; } = "failed"; // default
        public string? Message { get; set; }           // optional extra info
        public string? PaymentId { get; set; }         // optional, if you want to include
    }
}
