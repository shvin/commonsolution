using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.AzureTableStorage.Entities
{
    public class DocumentBatchEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? ParentDocumentPublicId { get; set; }
        
        // Core batch info
        public int StartPage { get; set; }
        public int EndPage { get; set; }
        public string FileName { get; set; } = string.Empty; // e.g batch filename
        public string FileUrl { get; set; } = string.Empty;  // public path
        public Boolean IsFirstPagesExcerpt { get; set; } = false;
        public Boolean IsLastPagesExcerpt { get; set; } = false;

        public static DocumentBatchEntity CreateNew(string saaSTenantId, string parentDocumentPublicId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new DocumentBatchEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow,
                ParentDocumentPublicId = parentDocumentPublicId
            };
            
            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);
            
            return entity;
        }
    }
}
