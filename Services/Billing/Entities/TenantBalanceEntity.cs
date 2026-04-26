using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Billing.Entities
{
    public class TenantBalanceEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string PlanCode { get; set; } = "FREE";

        public long TokenBalance { get; set; }
        public long MonthTokensUsed { get; set; }
        public bool OverageEnabled { get; set; }

        public long SoftWarnThresholdTokens { get; set; }  // e.g. 80% of monthly tokens
        public long HardStopThresholdTokens { get; set; }  // e.g. 100% of monthly tokens
        public static TenantBalanceEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("TNB");

            var entity = new TenantBalanceEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
