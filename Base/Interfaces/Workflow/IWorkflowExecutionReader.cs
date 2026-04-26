using CS.Base.Domain.WorkflowEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowExecutionReader
    {
        Task<WorkflowExecutionDetailViewModel?> GetExecutionDetailsAsync(
            string tenantId, string workflowExecutionPublicId);

        Task<List<WorkflowStepViewModel>> GetExecutionStepsAsync(
            string tenantId, string workflowExecutionPublicId);
    }
}
