using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimEstimateLineItemValidationResultEntity : BaseTableEntity
    {
        public string EstimateLineItemPublicId { get; set; } = default!;

        public string SummaryConclusion { get; set; } = default!;
        public string Recommendation { get; set; } = default!;
        public string GuidelineReference { get; set; }
        public string FinalVerdict { get; set; } = default!;

        // Serialized JSON
        public string ValidationPointsJson { get; set; } = default!;

        public static ClaimEstimateLineItemValidationResultEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var entity = new ClaimEstimateLineItemValidationResultEntity
            {
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetPartitionKey(partitionKey: saaSTenantId);

            return entity;
        }
    }
}
