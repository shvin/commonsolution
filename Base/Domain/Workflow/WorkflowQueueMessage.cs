using CS.Base.Entities.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowQueueMessage
    {
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string WorkflowExecutionRowKey { get; set; } = default!; 
        public WorkflowDefinition WorkflowDefinition { get; set; } = default!;
    }
}
