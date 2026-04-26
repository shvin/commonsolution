using CS.Base.Enums;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Models
{
    public class WorkflowFailureInboxEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        // Audience & routing
        public FailureAudience Audience { get; set; }   // Internal | Partner
        public string? PartnerId { get; set; }

        // Target entity
        public string TargetEntityType { get; set; } = default!; // Claim | Case | Document
        public string TargetEntityPublicId { get; set; } = default!;

        // Workflow trace
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string StepName { get; set; } = default!;

        // Failure details
        public string FailureCode { get; set; } = default!;
        public string FailureMessage { get; set; } = default!;
        public DateTime OccurredAtUtc { get; set; }

        // Lifecycle
        public FailureStatus Status { get; set; } = FailureStatus.Pending;
        public int DeliveryAttempts { get; set; }
        public static WorkflowFailureInboxEntity CreateNew(string saaSTenantId, string createdBy, string targetEntityType, string targetEntityId, string workflowExecutionPublicId)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("WFF");

            var entity = new WorkflowFailureInboxEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                TargetEntityType = targetEntityType,
                TargetEntityPublicId = targetEntityId,
                WorkflowExecutionPublicId = workflowExecutionPublicId,
                CreatedOn = DateTime.UtcNow,
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }

}
