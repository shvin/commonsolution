using CS.Base.Entities.Workflow;
using CS.Services.Workflow.Models;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CS.Base.Interfaces.Workflow;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;

namespace CS.Services.Workflow
{
    public class WorkflowEngine
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly ILogger<WorkflowEngine> _logger;
        private readonly IServiceProvider _serviceProvider;
        public WorkflowEngine(
            IWorkflowAuditService workflowAuditService,
            ILogger<WorkflowEngine> logger,
            IServiceProvider serviceProvider)
        {
            _workflowAuditService = workflowAuditService ?? throw new ArgumentNullException(nameof(workflowAuditService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        /// <summary>
        /// Run the workflow using steps provided by the <paramref name="stepSource"/>.
        /// Uses the command instances configured in CommandWorkflow/Configurator,
        /// and links execution to existing WorkflowStep audit rows.
        /// </summary>
        public async Task RunAsync(
            WorkflowDefinition wfDef,
            IWorkflowStepSource stepSource,
            string workflowExecutionPublicId,
            CancellationToken cancellationToken = default)
        {
            if (wfDef == null) throw new ArgumentNullException(nameof(wfDef));
            if (stepSource == null) throw new ArgumentNullException(nameof(stepSource));
            if (string.IsNullOrWhiteSpace(workflowExecutionPublicId)) throw new ArgumentNullException(nameof(workflowExecutionPublicId));

            _logger.LogInformation(
                "WorkflowEngine: starting run for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                workflowExecutionPublicId);

            // 1) Get descriptors from step source (CommandWorkflowStepSource)
            var descriptors = (await stepSource.GetStepsAsync(cancellationToken)).ToList();

            if (!descriptors.Any())
            {
                _logger.LogWarning(
                    "WorkflowEngine: no steps returned from stepSource for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                    workflowExecutionPublicId);

                await _workflowAuditService.MarkWorkflowCompletedAsync(
                    wfDef.SaaSTenantId,
                    workflowExecutionPublicId,
                    WorkflowExecutionOutcome.Failed
                );

                return;
            }

            // 2) Link descriptors to existing WorkflowStep audit rows
            //    (these were already created by CreateWorkflowExecutionAsync)
            var steps = new List<(dynamic Descriptor, WorkflowStep StepEntity)>();
            int fallbackOrder = 1;

            foreach (var desc in descriptors)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Inputs JSON is still useful for debugging / future audit creation
                var inputsJson = desc.Inputs != null && desc.Inputs.Any()
                    ? JsonConvert.SerializeObject(desc.Inputs)
                    : "{}";

                // NOTE: Ideally this lookup should be by (tenant + workflowExecutionPublicId + step name / order).
                // For now we keep your existing GetWorkflowStepByStepName to avoid touching storage schema.
                var stepEntity = await _workflowAuditService.GetWorkflowStepByWorkflowExecutionPublicId(
                    wfDef.SaaSTenantId, workflowExecutionPublicId, desc.StepName);

                // If StepOrder not set in storage, fall back to descriptor order
                if (stepEntity.StepOrder <= 0)
                {
                    stepEntity.StepOrder = desc.StepOrder > 0
                        ? desc.StepOrder
                        : fallbackOrder;
                }

                steps.Add((desc, stepEntity));
                fallbackOrder++;
            }

            _logger.LogInformation(
                "WorkflowEngine: resolved {StepCount} steps for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                steps.Count,
                workflowExecutionPublicId);

            // ✅ NEW: initialize execution summary
            await _workflowAuditService.InitializeWorkflowExecutionAsync(
                wfDef.SaaSTenantId,
                workflowExecutionPublicId,
                totalSteps: steps.Count
            );

            foreach (var (descriptor, step) in steps)
            {
                _logger.LogInformation(
                    "Step configured | PublicId={PublicId}, WorkflowExecutionPublicId={WorkflowExecutionPublicId}, StepName={StepName}, Status={Status}",
                    step.PublicId,
                    step.WorkflowExecutionPublicId,
                    step.StepName,
                    step.Status
                );
            }

            // 3) Shared workflow context (used across commands)
            var context = new WorkflowContext
            {
                SaaSTenantId = wfDef.SaaSTenantId,
                WorkflowTarget = new WorkflowTarget(wfDef.TargetEntityType, wfDef.TargetEntityId),

                workflowExecutionPublicId = workflowExecutionPublicId,

                Services = _serviceProvider,          // 🔥 REQUIRED for Logger
                CancellationToken = cancellationToken // 🔥 REQUIRED for retries/delay
            };

            int completedStepsCount = 0;   // ✅ NEW (engine-local)

            string currentWorkflowStep = string.Empty;
            int failedStepOrder = 0;

            // 4) Execute steps sequentially, using commands from descriptors
            foreach (var item in steps.OrderBy(s => s.StepEntity.StepOrder))
            {
                var desc = item.Descriptor;
                var stepEntity = item.StepEntity;

                currentWorkflowStep = stepEntity.StepName;
                failedStepOrder = stepEntity.StepOrder;

                cancellationToken.ThrowIfCancellationRequested();

                // 🚨 STOP if previous step failed
                if (context.LastError != null || context.StopExecution)
                    break;

                // Let BaseCommand know which step to attach logs / status to
                context.CurrentWorkflowExecutionStepPublicId = stepEntity.PublicId;

                try
                {
                    var commandName = (string?)desc.CommandName ?? desc.StepName;

                    /*_logger.LogInformation(
                        $"WorkflowEngine: executing step '{StepName}' (StepPublicId={StepPublicId}, Command={CommandName})",
                        desc.StepName,
                        stepEntity.PublicId,
                        commandName);*/

                    // Push descriptor inputs into the context so commands can read them
                    if (desc.Inputs != null)
                    {
                        foreach (var kvp in desc.Inputs)
                        {
                            context.Set(kvp.Key, kvp.Value);
                        }
                    }

                    // 👉 NEW: use the actual command instance from the configurator
                    if (desc.Command == null)
                    {
                        throw new InvalidOperationException(
                            $"No command instance configured for step '{desc.StepName}'.");
                    }

                    await desc.Command.ExecuteAsync(context);

                    // 🔒 Guard: command may have requested stop or recorded error
                    if (context.LastError != null || context.StopExecution)
                        throw new Exception(
                            $"Step '{stepEntity.StepName}' did not complete successfully.");

                    // ✅ step completed successfully
                    completedStepsCount++;

                    // ✅ NEW: record successful step at workflow level
                    await _workflowAuditService.MarkWorkflowStepSucceededAsync(
                        wfDef.SaaSTenantId,
                        workflowExecutionPublicId,
                        stepEntity.StepName,
                        stepEntity.PublicId,
                        stepEntity.StepOrder
                    );

                    // If a command requests to stop the workflow, honor it
                    if (context.StopExecution)
                    {
                        /*_logger.LogWarning(
                            "WorkflowEngine: execution stopped by command at step '{StepName}' for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                            desc.StepName,
                            workflowExecutionPublicId);*/
                        break;
                    }
                }
                catch (WorkflowCommandException ex)
                {
                    throw (ex);
                }
                catch (Exception ex)
                {
                    /*_logger.LogError(
                        ex,
                        "WorkflowEngine: step '{StepName}' failed for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                        item.Descriptor.StepName,
                        workflowExecutionPublicId);*/

                    // Let commands/ BaseCommand handle step status; engine ensures workflow-level failure
                    context.LastError = ex;

                    // 1. Mark the workflow as failed
                    // ✅ NEW: mark workflow failure with exact step metadata

                    WorkflowExecutionOutcome outcome;

                    if (context.LastError == null)
                    {
                        outcome = WorkflowExecutionOutcome.Succeeded;
                    }
                    else if (completedStepsCount > 0)
                    {
                        outcome = WorkflowExecutionOutcome.PartiallyCompleted;
                    }
                    else
                    {
                        outcome = WorkflowExecutionOutcome.Failed;
                    }

                    await _workflowAuditService.MarkWorkflowFailedAsync(
                        wfDef.SaaSTenantId,
                        workflowExecutionPublicId,
                        failedStepName: currentWorkflowStep,
                        failedStepPublicId: steps
                            .First(s => s.StepEntity.StepName == currentWorkflowStep)
                            .StepEntity.PublicId,
                        failedStepOrder: failedStepOrder,
                        errorMessage: context.LastError.Message,
                        outcome
                    );

                    // STEP 4.3 — persist workflow failure
                    await _workflowAuditService.MarkWorkflowFailedAsync(
                        wfDef.SaaSTenantId,
                        workflowExecutionPublicId,
                        failedStepName: currentWorkflowStep,
                        failedStepPublicId: steps
                            .First(s => s.StepEntity.StepName == currentWorkflowStep)
                            .StepEntity.PublicId,
                        failedStepOrder: failedStepOrder,
                        errorMessage: context.LastError.Message,
                        outcome
                    );

                    // 🔔 STEP 4.4 — **NOTIFY downstream / not-started commands**
                    var failureContext = new WorkflowFailureContext
                    {
                        SaaSTenantId = wfDef.SaaSTenantId,
                        WorkflowExecutionPublicId = workflowExecutionPublicId,

                        FailedStepName = currentWorkflowStep,
                        FailedStepOrder = failedStepOrder,
                        CompletedStepsCount = completedStepsCount,

                        Error = context.LastError,
                        Target = context.WorkflowTarget,
                        Services = _serviceProvider
                    };

                    foreach (var (descriptor, _) in steps)
                    {
                        if (descriptor.Command is IWorkflowFailureHandler handler)
                        {
                            try
                            {
                                await handler.OnWorkflowFailedAsync(failureContext);
                            }
                            catch (Exception notifyEx)
                            {
                                _logger.LogError(
                                    notifyEx,
                                    "WorkflowEngine: failure handler threw for WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                                    workflowExecutionPublicId);
                            }
                        }
                    }

                    return;
                }
            }

            // 5) Final workflow completion status
            if (context.LastError == null)
            {
                // 1. Mark the workflow as failed
                await _workflowAuditService.UpdateWorkflowCompletionAsync(
                    wfDef.SaaSTenantId,
                    workflowExecutionPublicId,
                    success: true,
                    errorMessage: "",
                    retries: 0);

                _logger.LogInformation(
                    "WorkflowEngine: workflow completed successfully. WorkflowExecutionPublicId={WorkflowExecutionPublicId}",
                    workflowExecutionPublicId);
            }
            else
            {
                // 1 Collect abandoned steps
                var abandonedSteps = steps
                    .Where(s => s.StepEntity.StepOrder > failedStepOrder)
                    .Select(s => s.Descriptor.StepName)
                    .ToList();

                // 2 Mark abandoned steps as Abandoned

                foreach (var (_, futureStep) in steps.Where(s => s.StepEntity.StepOrder > failedStepOrder))
                {
                    await _workflowAuditService.MarkStepAbandonedAsync(
                        wfDef.SaaSTenantId,
                        futureStep.PublicId);
                }

                // 3️ Build a consolidated abandoned step list for logging/audit
                string abandonedList = abandonedSteps.Any()
                    ? string.Join(", ", abandonedSteps)
                    : "(none)";

                // 4️ Mark workflow failed with abandoned list included
                /*await _workflowAuditService.UpdateWorkflowCompletionAsync(
                    wfDef.SaaSTenantId,
                    workflowExecutionPublicId,
                    success: false,
                    errorMessage:
                        $"Step '{currentWorkflowStep}' failed: {context.LastError.Message}. " +
                        $"Abandoned steps: {abandonedList}",
                    retries: 0);*/

                WorkflowExecutionOutcome outcome;

                if (context.LastError == null)
                {
                    outcome = WorkflowExecutionOutcome.Succeeded;
                }
                else if (completedStepsCount > 0)
                {
                    outcome = WorkflowExecutionOutcome.PartiallyCompleted;
                }
                else
                {
                    outcome = WorkflowExecutionOutcome.Failed;
                }


                await _workflowAuditService.MarkWorkflowCompletedAsync(
                    wfDef.SaaSTenantId,
                    workflowExecutionPublicId,
                    outcome
                );

                _logger.LogWarning(
                    $"Workflow {workflowExecutionPublicId} finished with " +
                    $"Error : {context.LastError.Message}." +
                    $"Abandoned steps {abandonedList}");
            }
        }
    }
}