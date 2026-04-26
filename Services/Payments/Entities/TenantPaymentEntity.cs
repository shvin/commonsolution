using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Payments.Entities
{
    public class TenantPaymentEntity : BaseTableEntity
    {
        public string TenantId { get; set; } = string.Empty;
        public string AppName { get; set; } = string.Empty; // ClaimsGENIE / LegalGENIE
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
        public string? RazorpayInvoiceId { get; set; }
        public string? InvoiceUrl { get; set; }
        public int Amount { get; set; } // stored in paise
        public long CreditedTokens { get; set; }
        public string Currency { get; set; } = "INR";
        public string Status { get; set; } = "created"; // created, verified, failed
        public string Notes { get; set; } = string.Empty;
        public string Receipt { get; set; } = string.Empty;

        public TenantPaymentEntity() { }

        public TenantPaymentEntity(string tenantId, string appName, string razorpayOrderId, int amount, string currency, string receipt)
        {
            PartitionKey = tenantId; // 🔑 group all payments by Tenant
            RowKey = BaseTableEntity.GenerateRowKey("PAY"); // unique row key

            TenantId = tenantId;
            AppName = appName;
            RazorpayOrderId = razorpayOrderId;
            Amount = amount;
            Currency = currency;
            Receipt = receipt;
            Status = "created";
            CreatedBy = "PaymentService";
            CreatedOn = DateTime.UtcNow;
        }
    }
}
