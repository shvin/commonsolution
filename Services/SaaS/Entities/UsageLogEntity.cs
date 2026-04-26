using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CS.Base.Interfaces;
using CS.Base.Utilities;
using CS.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using Microsoft.Graph.Models;

namespace CS.Services.SaaS.Entities
{
    public class UsageLogEntity : BaseTableEntity
    {
        public string FeatureCode { get; set; } = default!;
        public string TenantId { get; set; } = default!;   // You can also use this as PartitionKey if preferred

        public DateTime UsageDate { get; set; } = DateTime.UtcNow.Date;
        public int UsageCount { get; set; }

        /*public string? UserId { get; set; } // optional, useful for per-user limits*/
        public string? MetadataJson { get; set; } // optional, for extra audit info
        public static UsageLogEntity CreateNew(string saaSTenantId, string featureCode, DateTime usageDate, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("ULE");

            var entity = new UsageLogEntity
            {
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow, // ✅ Utc
                UsageDate = usageDate,
                UsageCount = 1
            };

            entity.SetGeneratedKeysForUsageLog(partitionKey: saaSTenantId, featureCode: featureCode, "");

            return entity;
        }
    }
}
