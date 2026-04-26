using CS.Base.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Entities
{
    public class MetricEntity: BaseTableEntity
    {
        public string? SourceEntityPublicId { get; set; }

        // Core fields
        public string? MetricName { get; set; }
        public string? Value { get; set; }
        public string? Notes { get; set; }
        public string? Reasoning { get; set; }
        public string? References { get; set; }

        // Confidence metadata
        public string? ConfidenceLabel { get; set; }
        public double? ConfidenceValue { get; set; }

        // Optional enrichment
        public string? Source { get; set; }      // e.g. "LLM:gpt-4o"
        public string? Category { get; set; }    // e.g. "ClaimMetrics" / "FraudCheck"
        public string? Tags { get; set; }        // comma-separated labels for filtering
        public string? PreviousValue { get; set; }
        public string? ChangeDirection { get; set; } // "Increase", "Decrease", "Unchanged", or "N/A"
        public static MetricEntity CreateNew(string saaSTenantId, string sourceEntityPublicId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("MET");

            var entity = new MetricEntity
            {
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow,
                SourceEntityPublicId = sourceEntityPublicId
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
