using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowOrchestrator
    {
        Task ExecuteAsync(string tenantId, string workflowExecutionPublicId, WorkflowTriggerSource triggerSource, CancellationToken cancellationToken = default);
    }
}
