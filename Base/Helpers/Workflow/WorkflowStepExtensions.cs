using CS.Base.Entities.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Workflow
{
    public static class WorkflowStepExtensions
    {
        public static string? GetInput(this WorkflowDefinitionStep step, string key)
        {
            if (step.Inputs == null) return null;
            return step.Inputs.TryGetValue(key, out var value) ? value : null;
        }
    }
}
