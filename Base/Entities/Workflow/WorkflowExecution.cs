using CS.Base.Entities.Common;
using CS.Base.Enums;
using CS.Base.Entities.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Workflow
{
    public class WorkflowExecution: BaseEntity
    {
        private string _prefix = "EV";
        public string PublicId { get; set; }
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = default!;
        public WorkflowType Type { get; set; }
        
        // ✅ Decoupled target reference
        public string TargetEntityType { get; set; } = null!;   // e.g., "Claim", "PurchaseOrder"
        public string TargetEntityId { get; set; } = null!;     // e.g., "CLM-123" or "PO-42"
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public int AllowedRetries { get; set; } = 3;
        public int CompletedRetries { get; set; } = 0;
        public bool IsProcessed { get; set; } = false;
        public bool IsSuccessful { get; set; } = false;
        public string? LastWorkflowStep { get; set; }
        public string? ErrorType { get; set; }
        public string? Payload { get; set; }
        public ICollection<WorkflowExecutionLog>? WorkflowExecutionLogs { get; set; }
    }
}
