using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Workflow;

namespace CS.Base.Domain.Workflow
{
    /// <summary>
    /// Represents one configured workflow step inside CommandWorkflow.
    /// This structure is consumed by CommandWorkflowStepSource,
    /// which the unified WorkflowEngine uses to produce step descriptors.
    /// </summary>
    public class ConfiguredStep
    {
        public string Name { get; }
        public string CommandName { get; }
        public int StepOrder { get; }
        public Dictionary<string, string> Inputs { get; }
        public IWorkflowCommand CommandInstance { get; }

        public ConfiguredStep(
            string name,
            string commandName,
            int stepOrder,
            Dictionary<string, string> inputs,
            IWorkflowCommand commandInstance)
        {
            Name = name;
            CommandName = commandName;
            StepOrder = stepOrder;
            Inputs = inputs;
            CommandInstance = commandInstance;
        }
    }

    /// <summary>
    /// OLD: CommandWorkflow only stored a _commands list.
    /// NEW: We store a list of configured steps (ConfiguredStep) with metadata,
    /// allowing QueueProcessor to dynamically construct steps, & MVC + Queue to share the same engine.
    /// </summary>
    public class CommandWorkflow
    {
        private readonly List<ConfiguredStep> _steps = new();
        private readonly IWorkflowAuditService _workflowAuditService;
        private Func<IWorkflowCommand, WorkflowContext, Task<bool>>? _onAfterEach;
        private Func<WorkflowContext, Task>? _onAfterAll;
        private readonly string _workflowExecutionId;
        private readonly string _saaSTenantId;

        public CommandWorkflow(string saaSTenantId, string workflowExecutionId, IWorkflowAuditService workflowAuditService)
        {
            _workflowExecutionId = workflowExecutionId;
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
        }

        // -----------------------------
        // 🔵 ADDING STEPS (NEW API)
        // -----------------------------

        /// <summary>
        /// Add a step with full metadata.
        /// The configurator will call this when building the workflow.
        /// </summary>
        public void AddStep(
            string stepName,
            IWorkflowCommand commandInstance,
            Dictionary<string, string>? inputs = null,
            int stepOrder = 0,
            string? commandNameOverride = null)
        {
            var step = new ConfiguredStep(
                name: stepName,
                commandName: commandNameOverride ?? commandInstance.Name,
                stepOrder: stepOrder,
                inputs: inputs ?? new Dictionary<string, string>(),
                commandInstance: commandInstance);

            _steps.Add(step);
        }

        // Backwards compatible: allow adding raw commands without metadata
        public void AddCommand(IWorkflowCommand commandInstance)
        {
            AddStep(commandInstance.Name, commandInstance);
        }

        /// <summary>
        /// Expose steps so that CommandWorkflowStepSource can read them.
        /// This is essential for unified MVC/Queue execution via WorkflowEngine.
        /// </summary>
        public IReadOnlyList<ConfiguredStep> GetSteps() => _steps;

        // -----------------------------
        // 🔵 HOOKS
        // -----------------------------
        public void SetOnAfterEach(Func<IWorkflowCommand, WorkflowContext, Task<bool>> onAfterEach)
            => _onAfterEach = onAfterEach;

        public void SetOnAfterAll(Func<WorkflowContext, Task> hook)
            => _onAfterAll = hook;

        // -----------------------------
        // 🔵 RUNTIME EXECUTION (STILL USED FOR RAW EXECUTION)
        // WorkflowEngine will ALWAYS use GetSteps + StepInstance.ExecuteAsync()
        // -----------------------------
        public async Task ExecuteAllAsync(WorkflowContext context)
        {
            foreach (var step in _steps.OrderBy(s => s.StepOrder))
            {
                await step.CommandInstance.ExecuteAsync(context);

                if (context.StopExecution)
                    break;

                if (_onAfterEach != null)
                {
                    bool shouldContinue = await _onAfterEach(step.CommandInstance, context);
                    if (!shouldContinue)
                        break;
                }
            }

            if (_onAfterAll != null)
                await _onAfterAll.Invoke(context);
        }

        public async Task ExecuteCommandAsync(IWorkflowCommand command, WorkflowContext context)
        {
            await command.ExecuteAsync(context);
        }
    }
}
