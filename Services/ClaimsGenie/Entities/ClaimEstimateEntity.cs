using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimEstimateEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string ClaimPublicId { get; set; } = default!;
        public string Level { get; set; } = default!;
        public string Section { get; set; } = default!;
        public int Page { get; set; }

        public static ClaimEstimateEntity CreateNew(string saaSTenantId, string claimPublicId, string level, string section, int page, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("EST");

            var entity = new ClaimEstimateEntity
            {
                PublicId = publicId,
                ClaimPublicId = claimPublicId,
                Level = level, 
                Section = section, 
                Page = page,
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetPartitionKey(partitionKey: saaSTenantId);

            return entity;
        }
    }
}
