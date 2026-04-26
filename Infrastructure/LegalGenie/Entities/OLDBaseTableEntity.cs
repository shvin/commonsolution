using Azure.Data.Tables;
using Azure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces;

namespace CS.Infra.LegalGenie.Entities
{
    public abstract class OLDBaseTableEntity : ITableEntity, IAuditEntity
    {
        public string PartitionKey { get; set; } = default!;
        public string RowKey { get; set; } = default!;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = "system";
        public DateTime? UpdatedOn { get; set; }
        public string? UpdatedBy { get; set; }

        public void SetKeys(string partitionKey, string rowKey)
        {
            PartitionKey = partitionKey;
            RowKey = rowKey;
        }

        public static string GenerateRowKey(string prefix = "", bool useTimestamp = true)
        {
            var timestamp = useTimestamp ? DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") : "";
            return $"{prefix}{(useTimestamp ? "-" : "")}{timestamp}-{Guid.NewGuid()}";
        }
    }
}
