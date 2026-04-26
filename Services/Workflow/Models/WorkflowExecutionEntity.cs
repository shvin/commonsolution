using CS.Base.Entities.Common;
using CS.Base.Enums;
using CS.Base.Entities.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Base.Utilities;
using CS.Base.Domain.Workflow;

namespace CS.Services.Workflow.Models
{
    public class WorkflowExecutionEntity: BaseTableEntity
    {
        public string SaaSTenantId { get; set; } = default!;
        public string PublicId { get; set; }
        public WorkflowType Type { get; set; }

        public string Description { get; set; } = default!;

        // ✅ Decoupled target reference
        public string ReferenceId { get; set; }
        public string TargetEntityType { get; set; } = null!;   // e.g., "Claim", "PurchaseOrder"
        public string TargetEntityId { get; set; } = null!;     // e.g., "CLM-123" or "PO-42"
        public string? Payload { get; set; }

        public int TotalSteps { get; set; } = 0;

        // ✅ NEW – execution summary
        public int CompletedStepCount { get; set; } = 0;

        public string? LastSuccessfulStepName { get; set; }
        public string? LastSuccessfulStepPublicId { get; set; }

        public string? FailedStepName { get; set; }
        public string? FailedStepPublicId { get; set; }

        public int? FailedStepOrder { get; set; }

        public WorkflowExecutionOutcome Outcome { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
        public int AllowedRetries { get; set; } = 3;
        public int CompletedRetries { get; set; } = 0;
        public bool IsProcessed { get; set; } = false;
        public bool IsSuccessful { get; set; } = false;
        public string? LastWorkflowStep { get; set; }
        public string? ErrorType { get; set; }

        public static WorkflowExecutionEntity CreateNew(string saaSTenantId, string createdBy, string targetEntityType, string targetEntityId)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("WFE");

            var entity = new WorkflowExecutionEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                TargetEntityType = targetEntityType,
                TargetEntityId = targetEntityId,
                CreatedOn = DateTime.UtcNow,
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
