using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Worker.Workflow.Interfaces
{
    public interface IWorkflowConfiguratorFactory
    {
        WorkflowConfigurator? GetConfigurator(string workflowName);
    }
}
