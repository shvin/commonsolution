using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowExecutionDto
    {
        public string SaaSTenantId { get; set; } = default!;
        public string PublicId { get; set; }
        public string Rowkey { get; set; }
        public WorkflowType Type { get; set; }
        public string TargetEntityType { get; set; } = null!;   // e.g., "Claim", "PurchaseOrder"
        public string TargetEntityId { get; set; } = null!;     // e.g., "CLM-123" or "PO-42"
        public bool IsProcessed { get; set; } = false;
        public bool IsSuccessful { get; set; } = false;
        public int TotalSteps { get; set; } = 0;
        public int CompletedStepCount { get; set; } = 0;

        public string? LastSuccessfulStepName { get; set; }
        public string? LastSuccessfulStepPublicId { get; set; }

        public string? FailedStepName { get; set; }
        public string? FailedStepPublicId { get; set; }

        public int? FailedStepOrder { get; set; }

        public WorkflowExecutionOutcome Outcome { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}
