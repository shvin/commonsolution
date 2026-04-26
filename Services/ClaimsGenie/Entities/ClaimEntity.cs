using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimEntity: BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string ClaimNumber { get; set; } = default!;
        public string InsuredName { get; set; } = default!;
        public string LossAddress { get; set; } = default!;
        public DateTime LossDate { get; set; } = DateTime.UtcNow;
        public string PolicyNumber { get; set; } = default!;
        public string Source { get; set; } = default!;
        public string Status { get; set; } = default!;
        public static ClaimEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("ICL");

            var entity = new ClaimEntity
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
