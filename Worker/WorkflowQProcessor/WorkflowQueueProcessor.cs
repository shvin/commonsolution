using Azure.Messaging.ServiceBus;
using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Workflow;
using CS.Services.Workflow;
using CS.Services.Workflow.Implementations;
using CS.Worker.WorkflowQProcessor.Models;
using CS.Worker.WorkflowQProcessor.QMessageHandlers;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.ServiceBus;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ExecutionContext = Microsoft.Azure.WebJobs.ExecutionContext;
using WrkflowEngine = CS.Services.Workflow.WorkflowEngine;

namespace CS.Worker.Workflow
{
    public class WorkflowQueueProcessor
    {
        private readonly WorkflowMessageHandler _handler;
        public WorkflowQueueProcessor(WorkflowMessageHandler handler)
        {
            _handler = handler;
        }

        [FunctionName("ExecuteLegalWorkflows")]
        public async Task RunLegalWorkflows(
        [ServiceBusTrigger("%ServiceBus:LegalQueueName%", Connection = "ServiceBus:ConnectionString")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        ExecutionContext executionContext,
        CancellationToken cancellationToken)
        {
            var invocationContext = new WorkflowInvocationContext
            {
                InvocationId = executionContext.InvocationId.ToString(),
                FunctionName = executionContext.FunctionName
            };

            await _handler.HandleAsync(message, messageActions, invocationContext, cancellationToken);
        }

        [FunctionName("ExecuteDocumentWorkflows")]
        public async Task RunDocumentWorkflows(
        [ServiceBusTrigger("%ServiceBus:DocumentQueueName%", Connection = "ServiceBus:ConnectionString")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        ExecutionContext executionContext,
        CancellationToken cancellationToken)
        {
            var invocationContext = new WorkflowInvocationContext
            {
                InvocationId = executionContext.InvocationId.ToString(),
                FunctionName = executionContext.FunctionName
            };
            await _handler.HandleAsync(message, messageActions, invocationContext, cancellationToken);
        }
    }
}
