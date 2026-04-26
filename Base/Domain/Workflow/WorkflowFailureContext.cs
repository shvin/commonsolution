using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowFailureContext
    {
        public string SaaSTenantId { get; init; }
        public string WorkflowExecutionPublicId { get; init; }

        public string FailedStepName { get; init; }
        public int FailedStepOrder { get; init; }

        public int CompletedStepsCount { get; init; }

        public Exception Error { get; init; }

        public WorkflowTarget Target { get; init; }

        public IServiceProvider Services { get; init; }
    }
}
