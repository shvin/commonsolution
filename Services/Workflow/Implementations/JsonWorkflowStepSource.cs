using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Interfaces.Workflow;
using CS.Services.Workflow.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Implementations
{
    /// <summary>
    /// Produces steps directly from WorkflowDefinition JSON (MVC path).
    /// Many controllers simply receive a WorkflowDefinition over HTTP.
    /// This class exposes its wfDef.Steps as step descriptors.
    /// </summary>
    public class JsonWorkflowStepSource : IWorkflowStepSource
    {
        private readonly WorkflowDefinition _wfDef;

        public JsonWorkflowStepSource(WorkflowDefinition wfDef)
        {
            _wfDef = wfDef;
        }

        public Task<IReadOnlyList<WorkflowStepDescriptor>> GetStepsAsync(
            CancellationToken cancellationToken = default)
        {
            var steps = new List<WorkflowStepDescriptor>();
            int order = 1;

            foreach (var s in _wfDef.Steps)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var inputs = s.Inputs ?? new Dictionary<string, string>();

                steps.Add(new WorkflowStepDescriptor
                {
                    StepName = s.Name,
                    CommandName = string.IsNullOrWhiteSpace(s.Command) ? s.Name : s.Command,
                    StepOrder = order++,
                    Inputs = new Dictionary<string, string>(inputs)
                });
            }

            return Task.FromResult<IReadOnlyList<WorkflowStepDescriptor>>(steps);
        }
    }
}
