using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Entities
{
    public class DocumentProcessingBatchEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string DocumentProcessingId { get; set; } = default!;

        // Core metadata for billing, debugging, cost analytics
        public string OperationId { get; set; } = default!;
        public string ModelId { get; set; } = default!;
        public string TenantId { get; set; } = default!;
        public string FileName { get; set; } = default!;
        public int BatchIndex { get; set; }
        public int PageStart { get; set; }
        public int PageEnd { get; set; }
        public int PageCount { get; set; }

        // Pointers to blob storage
        public string? RequestPayloadBlobUrl { get; set; }
        public string? ResponsePayloadBlobUrl { get; set; }

        // Useful metrics for diagnostics
        public string Status { get; set; } = "Started";
        public double? PercentComplete { get; set; }

        public long? DurationMs { get; set; }       // processing duration
        public string? ErrorMessage { get; set; }   // if failed

        public static DocumentProcessingBatchEntity CreateNew(string saaSTenantId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new DocumentProcessingBatchEntity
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
