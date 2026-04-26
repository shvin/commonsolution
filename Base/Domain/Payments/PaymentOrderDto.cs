using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Payments
{
    public class PaymentOrderDto
    {
        public string OrderId { get; set; }
        public string CustomerId { get; set; }
        public int Amount { get; set; }
        public string Currency { get; set; }
    }
}
