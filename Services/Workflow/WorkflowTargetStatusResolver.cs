using CS.Base.Interfaces.Workflow;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow
{
    // Ref: https://chatgpt.com/c/6947997f-e76c-8321-b210-3ce3930d4efc
    public sealed class WorkflowTargetStatusResolver: IWorkflowTargetStatusResolver
    {
        private readonly IEnumerable<IWorkflowTargetStatusHandler> _handlers;
        private readonly ILogger<WorkflowTargetStatusResolver> _logger;

        public WorkflowTargetStatusResolver(
            IEnumerable<IWorkflowTargetStatusHandler> handlers
            , ILogger<WorkflowTargetStatusResolver> logger)
        {
            _handlers = handlers;
            _logger = logger;
        }

        /*public IWorkflowTargetStatusHandler? Resolve(string targetEntityType)
        {
            return _handlers.FirstOrDefault(
                h => h.TargetEntityType.Equals(
                    targetEntityType,
                    StringComparison.OrdinalIgnoreCase));
        }*/
        public IWorkflowTargetStatusHandler? Resolve(string targetEntityType)
        {
            if (string.IsNullOrWhiteSpace(targetEntityType))
            {
                _logger.LogWarning(
                    "WorkflowTargetStatusResolver: targetEntityType is NULL or empty");
                return null;
            }

            var handlersList = _handlers.ToList();

            _logger.LogInformation(
                "Resolving handler for TargetEntityType='{TargetEntityType}'. Registered handlers count={HandlerCount}",
                targetEntityType,
                handlersList.Count);

            if (handlersList.Count == 0)
            {
                _logger.LogError(
                    "No IWorkflowTargetStatusHandler implementations registered in DI.");
                return null;
            }

            foreach (var handler in handlersList)
            {
                _logger.LogInformation(
                    "Registered handler: {HandlerName}, TargetEntityType='{HandlerEntityType}'",
                    handler.GetType().Name,
                    handler.TargetEntityType);
            }

            var resolved = handlersList.FirstOrDefault(h =>
                string.Equals(
                    h.TargetEntityType?.Trim(),
                    targetEntityType.Trim(),
                    StringComparison.OrdinalIgnoreCase));

            if (resolved == null)
            {
                _logger.LogError(
                    "No handler matched TargetEntityType='{TargetEntityType}'. Available types: {AvailableTypes}",
                    targetEntityType,
                    string.Join(", ", handlersList.Select(h => h.TargetEntityType)));
            }
            else
            {
                _logger.LogInformation(
                    "Resolved handler '{HandlerName}' for TargetEntityType='{TargetEntityType}'",
                    resolved.GetType().Name,
                    targetEntityType);
            }

            return resolved;
        }
    }
}
