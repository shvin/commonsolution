using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Entities
{
    public class TenantWalletEntity : BaseTableEntity, IAdminEntity
    {
        public string PublicId { get; set; }
        public string TenantId { get; set; }
        public string RazorpayCustomerId { get; set; } = string.Empty;
        public double CurrentBalance { get; set; }
        public double TotalAdded { get; set; }
        public double TotalSpent { get; set; }

        public TenantWalletEntity() { }
        public TenantWalletEntity(string tenantId)
        {
            PartitionKey = tenantId;
            RowKey = BaseTableEntity.GenerateRowKey("TWL"); // unique row key
            TenantId = tenantId;
            CurrentBalance = 0;
            PublicId = PublicIdGenerator.GenerateWithTimestamp("TWL");
        }

        public void AddFunds(double amount)
        {
            TotalAdded += amount;
            CurrentBalance += amount;
        }

        public void DeductUsage(double amount)
        {
            TotalSpent += amount;
            CurrentBalance -= amount;
        }
        public string GetDisplayName() => PublicId;
        public string GetPartitionKey() => PartitionKey;
        public string GetRowKey() => RowKey;
        public string GetPublicId() => PublicId;
    }
}
