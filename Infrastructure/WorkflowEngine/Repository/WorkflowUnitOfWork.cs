using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.WorkflowEngine.Repository
{
    public class WorkflowUnitOfWork : IWorkflowUnitOfWork
    {
        public IWorkflowRepository WorkflowExecutions { get; }
        /*public IHearingRepository Hearings { get; }*/

        public WorkflowUnitOfWork(
            IWorkflowRepository workflowExecutionRepository/*,
            IHearingRepository hearingRepository*/)
        {
            WorkflowExecutions = workflowExecutionRepository;
            /*Hearings = hearingRepository;*/
        }
    }
}
