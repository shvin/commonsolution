using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Billing.Entities
{
    public class UsageLogEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string Feature { get; set; } = default!;      // "Chat","Whisper","DocIntel"
        public string Model { get; set; } = default!;
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens => PromptTokens + CompletionTokens;

        public decimal AmountUsd { get; set; }
        public string? Metadata { get; set; }
        public static UsageLogEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("TNU");

            var entity = new UsageLogEntity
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
