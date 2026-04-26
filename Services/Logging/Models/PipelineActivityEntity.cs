using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Logging.Models
{
    public class PipelineActivityEntity: BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string StepName { get; set; } = default!;       // e.g. "Split", "ExtractText", "IndexBatch"
        public string Status { get; set; } = default!;         // "Started", "Success", "Failed"
        public string Message { get; set; } = default!;        // Small message (500 chars)
        public string Data { get; set; } = default!;           // Extended JSON payload for UI
        public static PipelineActivityEntity CreateNew(string saaSTenantId)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("PIE");

            var entity = new PipelineActivityEntity
            {
                PublicId = publicId,
                CreatedBy = "system",
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
