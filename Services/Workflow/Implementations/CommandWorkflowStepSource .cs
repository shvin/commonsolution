using CS.Services.Workflow.Models;
using CS.Services.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces.Workflow;
using CS.Base.Domain.Workflow;

namespace CS.Services.Workflow.Implementations
{
    /// <summary>
    /// Produces steps from a CommandWorkflow instance.
    /// Queue workflows often use a configurator that calls workflow.AddStep(...).
    /// This class exposes those configurator-generated steps.
    /// </summary>
    public class CommandWorkflowStepSource : IWorkflowStepSource
    {
        private readonly CommandWorkflow _commandWorkflow;

        public CommandWorkflowStepSource(CommandWorkflow commandWorkflow)
        {
            _commandWorkflow = commandWorkflow;
        }

        public Task<IReadOnlyList<WorkflowStepDescriptor>> GetStepsAsync(
            CancellationToken cancellationToken = default)
        {
            var steps = new List<WorkflowStepDescriptor>();

            // CommandWorkflow must expose its registered steps.
            // If not yet exposed, add a GetSteps() method on CommandWorkflow.
            // Example: IEnumerable<ConfiguredStep> GetSteps();
            int order = 1;

            foreach (var step in _commandWorkflow.GetSteps())
            {
                cancellationToken.ThrowIfCancellationRequested();

                var inputs = step.Inputs ?? new Dictionary<string, string>();

                steps.Add(new WorkflowStepDescriptor
                {
                    StepName = step.Name,
                    CommandName = string.IsNullOrWhiteSpace(step.CommandName) ? step.Name : step.CommandName,
                    StepOrder = step.StepOrder > 0 ? step.StepOrder : order++,
                    Inputs = new Dictionary<string, string>(inputs),
                    Command = step.CommandInstance        // ← Inject command instance
                });
            }

            return Task.FromResult<IReadOnlyList<WorkflowStepDescriptor>>(steps);
        }
    }
}
