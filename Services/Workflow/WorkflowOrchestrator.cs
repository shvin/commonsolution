using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Workflow;
using CS.Services.Workflow.Implementations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow
{
    public class WorkflowOrchestrator : IWorkflowOrchestrator
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IWorkflowConfiguratorFactory _workflowConfiguratorFactory;
        private readonly WorkflowEngine _workflowEngine;
        private readonly IServiceProvider _serviceProvider;
        private readonly IWorkflowTargetStatusResolver _targetStatusResolver;
        private readonly ILogger<WorkflowOrchestrator> _logger;

        public WorkflowOrchestrator(
        IWorkflowAuditService workflowAuditService,
        IWorkflowConfiguratorFactory workflowConfiguratorFactory,
        WorkflowEngine workflowEngine,
        IWorkflowTargetStatusResolver targetStatusResolver,
        IServiceProvider serviceProvider,
        ILogger<WorkflowOrchestrator> logger)
        {
            _workflowAuditService = workflowAuditService
                ?? throw new ArgumentNullException(nameof(workflowAuditService));

            _workflowConfiguratorFactory = workflowConfiguratorFactory
                ?? throw new ArgumentNullException(nameof(workflowConfiguratorFactory));

            _workflowEngine = workflowEngine
                ?? throw new ArgumentNullException(nameof(workflowEngine));

            _targetStatusResolver = targetStatusResolver
                ?? throw new ArgumentNullException(nameof(targetStatusResolver));

            _serviceProvider = serviceProvider
                ?? throw new ArgumentNullException(nameof(serviceProvider));

            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }
        public async Task ExecuteAsync(
            string tenantId,
            string workflowExecutionPublicId,
            WorkflowTriggerSource source,
            CancellationToken ct)
        {
            // 1️⃣ Resolve workflow execution metadata
            var exec = await _workflowAuditService.GetTargetEntityDetailsAsync(workflowExecutionPublicId);

            var handler = _targetStatusResolver.Resolve(exec.TargetEntityType);

            try
            {
                // 2️⃣ Load workflow definition
                var wfDef = await _workflowAuditService.GetWorkflowDefinitionAsync(tenantId, workflowExecutionPublicId);

                // 3️⃣ Build command workflow
                var commandWorkflow = new CommandWorkflow(
                    wfDef.SaaSTenantId,
                    exec.Rowkey,
                    _workflowAuditService);

                var configurator =
                    _workflowConfiguratorFactory.GetConfigurator(wfDef.Type.ToString())
                    ?? throw new InvalidOperationException($"No configurator for {wfDef.Type}");

                await configurator.ConfigureAsync(
                    commandWorkflow,
                    wfDef,
                    new WorkflowContext(),
                    _serviceProvider,
                    workflowExecutionPublicId);

                // 4️⃣ Execute
                await _workflowEngine.RunAsync(
                    wfDef,
                    new CommandWorkflowStepSource(commandWorkflow),
                    workflowExecutionPublicId,
                    ct);
            }
            catch (Exception ex)
            {
                await _workflowAuditService.MarkDispatchFailureAsync(
                    workflowExecutionPublicId,
                    WorkflowErrorType.InfrastructureError,
                    ex.Message);

                await handler.MarkProcessorErrorAsync(
                    exec.SaaSTenantId,
                    exec.TargetEntityId,
                    ex.Message);

                throw;
            }
        }
    }
}
