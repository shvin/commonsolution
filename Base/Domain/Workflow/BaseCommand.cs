using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Llm;
using CS.Base.Domain.Llm.Models;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;

namespace CS.Base.Domain.Workflow
{
    public abstract class BaseCommand : IWorkflowCommand
    {
        public readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _workflowExecutionId;
        private readonly string _saaSTenantId;
        protected readonly WorkflowTarget _target;
        protected readonly IAIExecutionContextAccessor _aiContextAccessor;
        protected BaseCommand(
            string saaSTenantId, WorkflowTarget target,
            string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IAIExecutionContextAccessor aiContextAccessor)
        {
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _target = target;
            _workflowAuditService = workflowAuditService;
            _aiContextAccessor = aiContextAccessor;
        }
        public abstract string Name { get; }
        public abstract string Description { get; }
        public virtual int MaxRetries => 0;
        public virtual TimeSpan RetryDelay => TimeSpan.Zero;
        public async Task ExecuteAsync(WorkflowContext context)
        {
            _aiContextAccessor.Current = new AIExecutionContext
            {
                TenantId = _saaSTenantId,
                EntityPublicId = _target.EntityPublicId,
                ExecutionId = _workflowExecutionId,
                CommandName = Name,
                CorrelationId = Guid.NewGuid().ToString()
            };

            if (string.IsNullOrWhiteSpace(context.CurrentWorkflowExecutionStepPublicId))
                throw new InvalidOperationException(
                    $"StepExecutionPublicId was not provided for command '{Name}'. " +
                    $"The orchestrator must set this before calling ExecuteAsync().");

            string stepPublicId = context.CurrentWorkflowExecutionStepPublicId;

            int attempt = 0;
            bool success = false;
            Exception lastError = null;

            // ⭐ 1. Mark step as Running
            Console.WriteLine($"Marking {Name}: {stepPublicId} to Running");
            await _workflowAuditService.MarkStepRunningAsync(_saaSTenantId, stepPublicId);

            // ⭐ 2. Log "execution started"
            await BeforeExecute(context, new CommandResult
            {
                CommandName = Name,
                CommandDescription = Description,
                Success = true,
                Message = $"execution started : (Attempts : {attempt})",
                WorkflowExecutionStepPublicId = stepPublicId
            });

            while (attempt <= MaxRetries && !success)
            {
                try
                {
                    attempt++;

                    await ExecuteInternalAsync(context);
                    success = true;

                    // ⭐ 3. Mark step Completed
                    Console.WriteLine($"Marking {Name}: {stepPublicId} to Completed");
                    await _workflowAuditService.MarkStepCompletedAsync(_saaSTenantId, stepPublicId);

                    // ⭐ 4. Log success
                    await AfterExecute(context, new CommandResult
                    {
                        CommandName = Name,
                        Success = true,
                        Message = $"execution completed : (Attempts : {attempt})",
                        AttemptCount = attempt,
                        WorkflowExecutionStepPublicId = stepPublicId
                    });
                }
                catch (WorkflowCommandException ex)
                {
                    await LogFailureAttempt(stepPublicId, attempt, ex);

                    if (!ex.IsRetryable || attempt >= MaxRetries)
                    {
                        await HandleFinalFailure(context, stepPublicId, attempt, ex);
                        break;
                    }

                    await Task.Delay(RetryDelay);
                }
                catch (Exception ex)
                {
                    

                    var wrapped = new WorkflowCommandUnhandledException(Name, ex);

                    await LogFailureAttempt(stepPublicId, attempt, wrapped);

                    lastError = wrapped;
                    attempt++;

                    if (attempt > MaxRetries)
                    {
                        await HandleFinalFailure(context, stepPublicId, attempt, wrapped);
                        break;
                    }
                    else
                    {
                        await Task.Delay(RetryDelay);
                    }
                }
                finally
                {
                    _aiContextAccessor.Current = null;
                }
            }
        }
        protected abstract Task ExecuteInternalAsync(WorkflowContext context);
        protected virtual async Task BeforeExecute(WorkflowContext context, CommandResult result)
        {
            await _workflowAuditService.LogCommandResultAsync(
                _saaSTenantId ,_workflowExecutionId
                ,new CommandResult
                {
                    CommandName = Name,
                    CommandDescription = Description,
                    Success = true,
                    Message = result.Message,
                    WorkflowExecutionStepPublicId = context.CurrentWorkflowExecutionStepPublicId
                });

            context.Results.Add(result);
            //return Task.CompletedTask;
        }
        protected virtual async Task AfterExecute(WorkflowContext context, CommandResult result)
        {
            await _workflowAuditService.LogCommandResultAsync(
                _saaSTenantId, _workflowExecutionId
                , new CommandResult
                {
                    CommandName = Name,
                    CommandDescription = Description,
                    Success = true,
                    Message = result.Message,
                    WorkflowExecutionStepPublicId = context.CurrentWorkflowExecutionStepPublicId
                });

            context.Results.Add(result);
            //return Task.CompletedTask;
        }
        protected virtual Task OnError(WorkflowContext context, CommandResult result)
        {
            context.Results.Add(result);
            return Task.CompletedTask;
        }
        protected async Task LogCustomMessageAsync(
            WorkflowContext context,
            string message,
            bool success = true,
            int attemptCount = 0,
            Exception? exception = null)
        {
            var result = new CommandResult
            {
                CommandName = Name,
                CommandDescription = Description,
                Success = success,
                Message = message,
                AttemptCount = attemptCount,
                Exception = exception,
                WorkflowExecutionStepPublicId = context.CurrentWorkflowExecutionStepPublicId
            };

            await _workflowAuditService.LogCommandResultAsync(_saaSTenantId, _workflowExecutionId, result);
        }
        private async Task HandleFailureAsync(WorkflowContext context, WorkflowCommandException ex)
        {
            await _workflowAuditService.MarkStepFailedAsync(
                _saaSTenantId,
                context.CurrentWorkflowExecutionStepPublicId!);

            var request = new RecordWorkflowFailureRequestDto
            {
                Audience = context.Get<FailureAudience>("FailureAudience"),
                PartnerId = context.Get<string?>("PartnerId"),

                TargetEntityType = context.Get<string>("TargetEntityType"),
                TargetEntityPublicId = context.Get<string>("TargetEntityPublicId"),

                WorkflowExecutionPublicId = _workflowExecutionId,
                StepName = Name,

                FailureCode = ex.FailureCode,
                FailureMessage = ex.Message
            };

            await _workflowAuditService.RecordWorkflowFailureAsync(
                _saaSTenantId,
                request);
        }
        private async Task LogFailureAttempt(string stepPublicId, int attempt, Exception ex)
        {
            await _workflowAuditService.LogCommandResultAsync(
                _saaSTenantId,
                _workflowExecutionId,
                new CommandResult
                {
                    CommandName = Name,
                    Success = false,
                    Message = $"❌ Failed on attempt {attempt}: {ex.Message}",
                    Exception = ex,
                    AttemptCount = attempt,
                    WorkflowExecutionStepPublicId = stepPublicId
                });
        }
        private async Task HandleFinalFailure(WorkflowContext context, string stepPublicId, int attempt, WorkflowCommandException ex)
        {
            context.LastError = ex;
            context.StopExecution = true;

            // ⭐ 1. Mark step failed
            await _workflowAuditService.MarkStepFailedAsync(
                _saaSTenantId,
                stepPublicId);

            // ⭐ 2. Create final CommandResult (OLD behavior preserved)
            var errorResult = new CommandResult
            {
                CommandName = Name,
                Success = false,
                Message = $"Failed after {attempt} attempts",
                Exception = ex,
                AttemptCount = attempt,
                WorkflowExecutionStepPublicId = stepPublicId
            };

            // ⭐ 3. Log final failure result (OLD behavior preserved)
            await _workflowAuditService.LogCommandResultAsync(
                _saaSTenantId,
                _workflowExecutionId,
                errorResult);

            // ⭐ 4. Record failure in inbox (NEW behavior)
            await _workflowAuditService.RecordWorkflowFailureAsync(
                _saaSTenantId,
                new RecordWorkflowFailureRequestDto
                {
                    Audience = context.Get<FailureAudience>("FailureAudience"),
                    PartnerId = context.Get<string?>("PartnerId"),

                    TargetEntityType = _target.EntityType,
                    TargetEntityPublicId = _target.EntityPublicId,

                    WorkflowExecutionPublicId = _workflowExecutionId,
                    StepName = Name,

                    FailureCode = ex.FailureCode,
                    FailureMessage = ex.Message
                });

            // ⭐ 5. Invoke extension hook (OLD behavior preserved)
            await OnError(context, errorResult);
        }
    }
}
