using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.AzureTableStorage.Entities
{
    public class DocumentVersionEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string GenericDocumentPublicId { get; set; } = default!; 
        public string VersionId { get; set; } = Guid.NewGuid().ToString("N");
        public int VersionNumber { get; set; } = 1;
        public string ChangeSummary { get; set; }
        public static DocumentVersionEntity CreateNew(string saaSTenantId, string genericDocumentPublicId, string changeSummary, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("GDV");

            var entity = new DocumentVersionEntity
            {
                PublicId = publicId,
                GenericDocumentPublicId = genericDocumentPublicId,
                ChangeSummary = changeSummary,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
