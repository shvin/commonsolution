using Azure.Data.Tables;
using Azure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces;
using CS.Base.Utilities;
using System.Collections.Concurrent;

namespace CS.Infrastructure.AzureTableStorage.Entities
{
    public abstract class BaseTableEntity : ITableEntity, IAuditEntity
    {
        // ITableEntity Implementation
        public string PartitionKey { get; set; } = default!; // Usually the Parent ID, except for TenantEntity
        public string RowKey { get; set; } = default!; // Usually the Entity's own ID
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        // Audit Properties
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = "system";
        public DateTime? UpdatedOn { get; set; }
        public string? UpdatedBy { get; set; }

        // For the Root (Tenant): PK and RK are the same ID
        protected void SetRootKeys(string prefix)
        {
            var id = PublicIdGenerator.GenerateWithTimestamp(prefix);
            PartitionKey = id;
            RowKey = id;
        }
        // Use for Users, Clients, BusinessUnits (Stable IDs)
        protected void SetChildKeys(string parentId, string prefix)
        {
            PartitionKey = parentId; // For Webhooks, this is ClientId, because Webhooks are stable child entities of a Client
            RowKey = PublicIdGenerator.GenerateWithTimestamp(prefix);
        }

        // Use for WorkItems, Ledger, Notifications (Chronological IDs)
        protected void SetTimelineKeys(string parentId, string prefix)
        {
            PartitionKey = parentId;
            var id = PublicIdGenerator.GenerateWithTimestamp(prefix);
            // RowKey format: 2518423..._WDL-hex
            RowKey = $"{GenerateReverseTickRowKey()}_{id}";
        }
        // Use for API Keys and Global Lookups
        protected void SetApiKeyKeys(string keyPrefix)
        {
            // The prefix is what we use to find the record during Auth
            PartitionKey = keyPrefix;
            // We use "IDENTITY" because one prefix should only represent one key
            RowKey = "IDENTITY";
        }

        public void SetKeys(string partitionKeyPrefix = "TBL")
        {
            PartitionKey = PublicIdGenerator.GenerateWithTimestamp(partitionKeyPrefix);
            RowKey = $"{GenerateReverseTickRowKey()}_{PartitionKey}";
        }
        public void SetKeys(string partitionKey, string rowKey)
        {
            PartitionKey = partitionKey;
            RowKey = rowKey;
        }
        public string SetTenantKeys()
        {
            PartitionKey = PublicIdGenerator.GenerateWithTimestamp("TNT");
            RowKey = $"{PartitionKey}-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            return RowKey;
        }
        public string SetGeneratedKeysWithPublicId(string partitionKey, string publicId)
        {
            PartitionKey = partitionKey;
            RowKey = $"{publicId}-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            return RowKey;
        }
        public string SetGeneratedKeysForUsageLog(string partitionKey, string featureCode, string userId)
        {
            if (string.IsNullOrEmpty(userId))
                userId = "ALL";

            var usageDate = (DateTime.UtcNow.Date);
            
            PartitionKey = partitionKey;
            RowKey = $"{featureCode}-{usageDate.ToString("yyyyMMdd")}-{userId}";
            return RowKey;
        }
        public string SetPartitionKey(string partitionKey)
        {
            PartitionKey = partitionKey;
            RowKey = $"{PartitionKey}-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            return RowKey;
        }
        public static string GenerateRowKey(string prefix = "", bool useTimestamp = true)
        {
            var timestamp = useTimestamp ? DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") : "";
            return $"{prefix}{(useTimestamp ? "-" : "")}{PublicIdGenerator.GenerateWithTimestamp()}-{timestamp}";
        }

        // Helper to generate a RowKey that sorts newest first
        protected static string GenerateReverseTickRowKey()
        => (DateTime.MaxValue.Ticks - DateTime.UtcNow.Ticks).ToString("d19");
    }
}
