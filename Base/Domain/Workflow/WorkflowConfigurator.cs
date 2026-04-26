using CS.Base.Entities.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public abstract class WorkflowConfigurator
    {
        public virtual string Name => GetType().Name;
        public abstract Task ConfigureAsync(
            CommandWorkflow workflow,
            WorkflowDefinition workflowDefinition,
            WorkflowContext context,
            IServiceProvider serviceProvider,
            string publicId);
    }
}
