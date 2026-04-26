using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Workflow
{
    public class WorkflowDefinition
    {
        public string SaaSTenantId { get; set; } = default!;
        public string TrigerredBy { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string ReferenceId { get; set; } = null!;
        public string TargetEntityType { get; set; } = null!;   // e.g., "Claim", "PurchaseOrder"
        public string TargetEntityId { get; set; } = null!;     // e.g., "CLM-123" or "PO-42"
        public WorkflowExecutionMode ExecutionMode { get; set; } = WorkflowExecutionMode.Async;
        public WorkflowType Type { get; set; }
        public List<WorkflowDefinitionStep> Steps { get; set; }
    }
}
