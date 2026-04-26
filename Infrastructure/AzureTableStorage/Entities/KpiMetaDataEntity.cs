using CS.Base.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Entities
{
    public class KpiMetaDataEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string Domain { get; set; } = default!;
        public string KpiName { get; set; } = default!;       // e.g., LitigationPropensity, FraudIndication
        public string Description { get; set; } = default!;   // "desc"
        public string ValueType { get; set; } = default!;     // string / boolean / number
        public string ValueDescription { get; set; } = default!;
        public string Notes { get; set; } = default!;
        public string Reasoning { get; set; } = default!;
        public bool IsBoolean { get; set; } = true;
        public bool IsActive { get; set; } = true;

        // Helper method to initialize
        public static KpiMetaDataEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("ICL");

            var entity = new KpiMetaDataEntity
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
