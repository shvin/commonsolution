using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimEstimateLineItemEntity : BaseTableEntity
    {
        public int SlNo { get; set; } = 0;
        public string PublicId { get; set; } = default!;
        public string EstimateRowKeyId { get; set; } = default!;

        public string Category { get; set; } = default!;
        public string Selector { get; set; } = default!;
        public string CalculationFactor { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string Quantity { get; set; } = default!;
        public string RemoveCost { get; set; } = default!;
        public string ReplaceCost { get; set; } = default!;
        public string Tax { get; set; } = default!;
        public string OverheadAndProfit { get; set; } = default!;
        public string TotalCost { get; set; } = default!;
        public string AIReviewVerdict { get; set; } = default!;
        public string AIReviewSummary { get; set; } = default!;
        public static ClaimEstimateLineItemEntity CreateNew(string saaSTenantId, string estimateRowKeyId, int itemSerialNumber, string category, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("ESL");

            var entity = new ClaimEstimateLineItemEntity
            {
                PublicId = publicId,
                EstimateRowKeyId = estimateRowKeyId,
                SlNo = itemSerialNumber,
                Category = category,
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetKeys(
                partitionKey: saaSTenantId, 
                rowKey: $"ESL-{estimateRowKeyId}-{itemSerialNumber}");

            return entity;
        }
    }
}
