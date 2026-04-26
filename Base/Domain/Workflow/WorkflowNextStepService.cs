using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowNextStepService
    {
        private readonly WorkflowOutcomePolicyConfig _config;

        public WorkflowNextStepService(WorkflowOutcomePolicyConfig config)
        {
            _config = config;
        }

        public IReadOnlyList<WorkflowNextStep> GetNextSteps(
            WorkflowType workflowType,
            CaseSetupWorkflowStatus caseStatus)
        {
            var policy = _config.Policies
                .FirstOrDefault(p => p.WorkflowType == workflowType);

            if (policy == null)
                return Array.Empty<WorkflowNextStep>();

            var rule = policy.Rules
                .FirstOrDefault(r => r.When.CaseSetupWorkflowStatus == caseStatus);

            return rule?.NextSteps ?? new List<WorkflowNextStep>();
        }
    }
}
