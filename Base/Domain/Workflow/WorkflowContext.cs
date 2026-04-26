using CS.Base.Exceptions.Workflow;
using CS.Base.Interfaces.Logging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/* Enhanced Design: Context - Aware Command Pipeline
 * 1. Shared Workflow Context
 * A shared object passed to all steps to carry data (like inputs/outputs, flags, etc.):
 */

namespace CS.Base.Domain.Workflow
{
    public class WorkflowContext
    {
        public Dictionary<string, object> Data { get; } = new();
        public string SaaSTenantId { get; set; }
        public string CurrentStepName { get; set; }
        public WorkflowTarget WorkflowTarget { get; set; }
        public int WorkflowExecutionId { get; set; } /*= Guid.NewGuid();*/
        public string CurrentWorkflowExecutionStepPublicId { get; set; }
        public string workflowExecutionPublicId { get; set; }
        public List<CommandResult> Results { get; } = new();
        public bool StopExecution { get; set; } = false; // For conditional halts
        public Exception? LastError { get; set; } = null;
        /*public WorkflowException? LastError { get; set; }*/

        public T? Get<T>(string key) => Data.TryGetValue(key, out var value) ? (T)value : default;
        public void Set(string key, object value) => Data[key] = value;

        public IServiceProvider Services { get; set; } = default!;
        public CancellationToken CancellationToken { get; set; }
        public IPipelineActivityLogger Logger => 
            Services.GetRequiredService<IPipelineActivityLogger>();

    }
}
