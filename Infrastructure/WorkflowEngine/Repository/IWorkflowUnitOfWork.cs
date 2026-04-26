using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.WorkflowEngine.Repository
{
    public interface IWorkflowUnitOfWork
    {
        IWorkflowRepository WorkflowExecutions { get; }
        //IHearingRepository Hearings { get; }
        // Add others here as needed:
        // ICaseDocumentRepository Documents { get; }
    }
}
