using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowNextStepService
    {
        IReadOnlyList<WorkflowNextStepGroup> GetNextSteps(WorkflowOutcomeContext context);
    }
}
