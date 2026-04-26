using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowOutcomePolicyConfig
    {
        public List<WorkflowPolicyDefinition> Policies { get; set; } = new();
    }

    public sealed class WorkflowPolicyDefinition
    {
        public WorkflowType WorkflowType { get; set; }
        public List<WorkflowPolicyRule> Rules { get; set; } = new();
    }

    public sealed class WorkflowPolicyRule
    {
        public PolicyCondition When { get; set; } = default!;
        
        // 👇 NEW (common for all steps in this rule)
        public string Title { get; set; } = default!;
        public string Description { get; set; } = default!;
        
        public List<WorkflowNextStep> NextSteps { get; set; } = new();
    }

    public sealed class PolicyCondition
    {
        public CaseSetupWorkflowStatus? CaseSetupWorkflowStatus { get; set; }

        // 👇 NEW
        public string? FailedStep { get; set; }
        public string? LastSuccessfulStep { get; set; }

        public string? ErrorType { get; set; }
    }
    public sealed class WorkflowOutcomeContext
    {
        public WorkflowType WorkflowType { get; set; }

        public CaseSetupWorkflowStatus CaseSetupWorkflowStatus { get; set; }

        public string? FailedStep { get; set; }
        public string? LastSuccessfulStep { get; set; }

        public string? ErrorType { get; set; }
    }
}
