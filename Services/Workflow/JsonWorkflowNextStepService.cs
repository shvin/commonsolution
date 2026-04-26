using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow
{
    public sealed class JsonWorkflowNextStepService
    : IWorkflowNextStepService
    {
        private readonly WorkflowOutcomePolicyConfig _config;

        public JsonWorkflowNextStepService(WorkflowOutcomePolicyConfig config)
        {
            _config = config;
        }

        public IReadOnlyList<WorkflowNextStepGroup> GetNextSteps(
            WorkflowOutcomeContext ctx)
        {
            var policy = _config.Policies
                .FirstOrDefault(p => p.WorkflowType == ctx.WorkflowType);

            if (policy == null)
                return Array.Empty<WorkflowNextStepGroup>();

            var groups = policy.Rules
                .Where(r => Matches(r.When, ctx))
                .Select(r => new WorkflowNextStepGroup
                {
                    Title = r.Title,
                    Description = r.Description,
                    Steps = r.NextSteps
                })
                .ToList();

            return groups;
        }

        private static bool Matches(
            PolicyCondition when,
            WorkflowOutcomeContext ctx)
        {
            if (when.CaseSetupWorkflowStatus.HasValue &&
                when.CaseSetupWorkflowStatus != ctx.CaseSetupWorkflowStatus)
                return false;

            if (!string.IsNullOrWhiteSpace(when.FailedStep) &&
                !string.Equals(when.FailedStep, ctx.FailedStep, StringComparison.Ordinal))
                return false;

            if (!string.IsNullOrWhiteSpace(when.LastSuccessfulStep) &&
                !string.Equals(when.LastSuccessfulStep, ctx.LastSuccessfulStep, StringComparison.Ordinal))
                return false;

            if (!string.IsNullOrWhiteSpace(when.ErrorType) &&
                !string.Equals(when.ErrorType, ctx.ErrorType, StringComparison.Ordinal))
                return false;

            return true;
        }
    }
}
