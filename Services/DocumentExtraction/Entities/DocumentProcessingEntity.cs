using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Entities
{
    public class DocumentProcessingEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        // Details of file that is processed
        public string FileBlobUrlUrl { get; set; } = string.Empty;    // Blob Storage URL or path
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/pdf";
        public int TotalPages { get; set; }
        public int TotalBatches { get; set; }

        // Aggregated status: Succeeded / Partial / Failed
        public string Status { get; set; } = "Started";

        public int CompletedBatches { get; set; }
        public int FailedBatches { get; set; }

        public string? FinalMergedBlobUrl { get; set; }

        public static DocumentProcessingEntity CreateNew(string saaSTenantId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new DocumentProcessingEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow
            };
            
            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);
            
            return entity;
        }
    }
}
