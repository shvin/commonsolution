using Azure.Messaging.ServiceBus;
using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Workflow;
using CS.Services.Workflow;
using CS.Services.Workflow.Implementations;
using CS.Worker.WorkflowQProcessor.Models;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.ServiceBus;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WrkflowEngine = CS.Services.Workflow.WorkflowEngine;

namespace CS.Worker.WorkflowQProcessor.QMessageHandlers
{
    public class WorkflowMessageHandler
    {
        private readonly ILogger<WorkflowMessageHandler> _logger;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IServiceProvider _serviceProvider;
        private readonly IWorkflowConfiguratorFactory _workflowConfiguratorFactory;
        private readonly IWorkflowTargetStatusResolver _targetStatusResolver;
        private readonly IWorkflowOrchestrator _orchestrator;
        IWorkflowTargetStatusHandler? _handler = null;
        string tenantId = string.Empty;
        string targetEntityType = string.Empty;
        string targetEntityId = string.Empty;

        // ⭐ NEW: Unified Engine
        private readonly WrkflowEngine _workflowEngine;

        public WorkflowMessageHandler(
            IWorkflowConfiguratorFactory workflowConfiguratorFactory,
            ILogger<WorkflowMessageHandler> logger,
            IServiceProvider serviceProvider,
            IWorkflowAuditService workflowAuditService,
            IWorkflowTargetStatusResolver targetStatusResolver,
            IWorkflowOrchestrator orchestrator,
            WrkflowEngine workflowEngine)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _workflowAuditService = workflowAuditService;
            _workflowEngine = workflowEngine;     // ⭐ Injected unified engine
            _targetStatusResolver = targetStatusResolver;
            _orchestrator = orchestrator;
            _workflowConfiguratorFactory = workflowConfiguratorFactory;
        }

        public async Task HandleAsync(
            ServiceBusReceivedMessage qMessage,
            ServiceBusMessageActions messageActions,
            WorkflowInvocationContext invocationContext,
            CancellationToken cancellationToken)
        {
            string messageId = qMessage.MessageId;

            _logger.LogInformation("Queue message received (MessageId={MessageId})", messageId);

            try
            {
                // ------------------------------------------------------------
                // 1️ Fetch Entity details. Not dependent on payload. Required for resolver (below)
                // ------------------------------------------------------------
                WorkflowExecutionDto wkfExecDto = await _workflowAuditService.GetTargetEntityDetailsAsync(messageId);

                targetEntityType = wkfExecDto.TargetEntityType;
                targetEntityId = wkfExecDto.TargetEntityId;
                tenantId = wkfExecDto.SaaSTenantId;

                string publicId = messageId;
                string rowKey = wkfExecDto.Rowkey;

                _logger.LogInformation($"{messageId}: With RowKey {rowKey} will process {targetEntityType} with Id {targetEntityId} ");

                // ------------------------------------------------------------
                // 2 Identify domain handler.
                // ------------------------------------------------------------
                if (!string.IsNullOrWhiteSpace(targetEntityType))
                {
                    _handler = _targetStatusResolver.Resolve(targetEntityType);
                }

                if (_handler is not null)
                    _logger.LogInformation($"Identified {_handler.Name}");

                // ------------------------------------------------------------
                // 3 Deserialize WorkflowDefinition and check validity.
                // ------------------------------------------------------------
                var qMessageBody = qMessage.Body.ToString();
                _logger.LogInformation("Workflow message payload:\n{Payload}", qMessageBody);

                var workflowQueueMessage = JsonSerializer.Deserialize<WorkflowQueueMessage>(
                    qMessageBody,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                //throw new InvalidOperationException("Invalid or empty workflow definition.");

                var workflowDefinition = workflowQueueMessage.WorkflowDefinition;
                /*string publicId = workflowQueueMessage.WorkflowExecutionPublicId;
                string rowKey = workflowQueueMessage.WorkflowExecutionRowKey;*/

                if (workflowDefinition == null || workflowDefinition.Steps == null)
                    throw new InvalidOperationException("Invalid or empty workflow definition.");

                if (!Enum.TryParse<WorkflowType>(workflowDefinition.Name, out var workflowType))
                    throw new InvalidOperationException($"WorkflowType '{workflowDefinition.Name}' is invalid.");

                /*var targetEntityType = workflowDefinition?.TargetEntityType;
                var targetEntityId = workflowDefinition?.TargetEntityId;*/

                // ------------------------------------------------------------
                // 3️⃣ Build CommandWorkflow via Configurator
                // ------------------------------------------------------------
                var commandWorkflow = new CommandWorkflow(
                    workflowDefinition.SaaSTenantId,
                    rowKey,
                    _workflowAuditService);

                var context = new WorkflowContext();

                var configurator = _workflowConfiguratorFactory.GetConfigurator(workflowDefinition.Type.ToString())
                    ?? throw new InvalidOperationException($"No configurator found for {workflowDefinition.Name}");

                _logger.LogInformation($"Configurator {configurator.Name} found for {workflowDefinition.Name}");

                await configurator.ConfigureAsync(
                    commandWorkflow,
                    workflowDefinition,
                    context,
                    _serviceProvider,
                    publicId);

                _logger.LogInformation("CommandWorkflow configured with steps: {Steps}", string.Join(", ", commandWorkflow.GetSteps().Select(s => s.CommandName)));

                // ------------------------------------------------------------
                // 4️⃣ NEW: Convert CommandWorkflow → StepSource
                // ------------------------------------------------------------
                var stepSource = new CommandWorkflowStepSource(commandWorkflow);

                // ------------------------------------------------------------
                // 5️⃣ Execute using Unified WorkflowEngine
                // ------------------------------------------------------------

                if (_handler is not null)
                    await _handler.MarkWorkflowStartedAsync(tenantId, targetEntityId);

                await _workflowEngine.RunAsync(
                    workflowDefinition,
                    stepSource,
                    publicId,
                    cancellationToken);

                // ------------------------------------------------------------
                // 6️⃣ Workflow Completed Successfully
                // ------------------------------------------------------------

                if (_handler is not null)
                {
                    _logger.LogInformation("Marking {targetEntityId} as processed", targetEntityId);
                    await _handler.MarkWorkflowCompletedAsync(tenantId, targetEntityId);
                }

                await messageActions.CompleteMessageAsync(qMessage);
                _logger.LogInformation("[ServiceBus] Successfully processed message {MessageId}", messageId);

                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "[ServiceBus] Error processing message {MessageId}: {Err}",
                    messageId, ex.Message);

                // ⭐ CRITICAL: record workflow dispatch failure
                await _workflowAuditService.MarkDispatchFailureAsync(
                    workflowExecutionPublicId: qMessage.MessageId,
                    errorType: ex is InvalidOperationException
                        ? WorkflowErrorType.ConfigurationError
                        : WorkflowErrorType.InfrastructureError,
                    errorMessage: ex.Message);

                if (_handler is not null)
                    await _handler.MarkProcessorErrorAsync(tenantId, targetEntityId, ex.Message);

                // If the error is due to workflow validation → dead-letter
                if (ex is InvalidOperationException)
                {
                    // ⭐ CRITICAL: record workflow dispatch failure
                    await _workflowAuditService.MarkDispatchFailureAsync(
                        workflowExecutionPublicId: qMessage.MessageId,
                        errorType: ex is InvalidOperationException
                            ? WorkflowErrorType.ConfigurationError
                            : WorkflowErrorType.InfrastructureError,
                        errorMessage: ex.Message);

                    if (_handler is not null)
                        await _handler.MarkProcessorErrorAsync(tenantId, targetEntityId, ex.Message);

                    await messageActions.DeadLetterMessageAsync(qMessage, "ValidationError", ex.Message);
                }
                else
                {
                    await messageActions.AbandonMessageAsync(qMessage);
                }
            }
        }
    }
}
