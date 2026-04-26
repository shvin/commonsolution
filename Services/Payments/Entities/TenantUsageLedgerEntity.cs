using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Payments.Entities
{
    public class TenantUsageLedgerEntity : BaseTableEntity
    {
        public string TenantId { get; set; }
        public string FeatureCode { get; set; }
        public string Description { get; set; }
        public double AmountDeducted { get; set; }
        public DateTime UsedOn { get; set; }
        public string RelatedEntityId { get; set; }

        public TenantUsageLedgerEntity() { }
        public TenantUsageLedgerEntity(string tenantId, string feature, string desc, double amount, string refId)
        {
            PartitionKey = tenantId;
            RowKey = BaseTableEntity.GenerateRowKey("LDG"); // unique row key
            TenantId = tenantId;
            FeatureCode = feature;
            Description = desc;
            AmountDeducted = amount;
            UsedOn = DateTime.UtcNow;
            RelatedEntityId = refId;
        }
    }
}
