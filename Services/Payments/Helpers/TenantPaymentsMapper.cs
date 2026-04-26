using CS.Base.Domain.Payments;
using CS.Services.Payments.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Payments.Helpers
{
    public static class TenantPaymentsMapper
    {
        public static TenantPaymentDto ToDto(this TenantPaymentEntity entity)
        {
            return new TenantPaymentDto
            {
                TenantId = entity.TenantId,
                AppName = entity.AppName,
                RazorpayOrderId = entity.RazorpayOrderId,
                RazorpayPaymentId = entity.RazorpayPaymentId,
                Receipt = entity.Receipt,
                Amount = entity.Amount,
                Currency = entity.Currency,
                Status = entity.Status,
                CreatedOn = entity.CreatedOn,
                UpdatedOn = entity.UpdatedOn
            };
        }
    }
}
