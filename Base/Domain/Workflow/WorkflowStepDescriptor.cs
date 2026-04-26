using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowStepDescriptor
    {
        public string StepName { get; set; } = string.Empty;
        public string CommandName { get; set; } = string.Empty;
        public int StepOrder { get; set; } = 0;
        public Dictionary<string, string> Inputs { get; set; } = new();

        // NEW: Holds the actual command instance configured in the configurator
        public IWorkflowCommand? Command { get; set; }
    }
}
