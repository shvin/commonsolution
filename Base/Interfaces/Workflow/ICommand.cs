using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/* 2.Command Interface with Context */

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowCommand
    {
        string Name { get; }
        int MaxRetries { get; }
        TimeSpan RetryDelay { get; }

        Task ExecuteAsync(WorkflowContext context);
    }
}
