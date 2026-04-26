using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimDocumentEntity: BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? ClaimPublicId { get; set; }
        public string FileUrl { get; set; } = string.Empty;    // Blob Storage URL or path
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/pdf";
        public static ClaimDocumentEntity CreateNew(string saaSTenantId, string claimPublicId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new ClaimDocumentEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow,
                ClaimPublicId = claimPublicId
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
