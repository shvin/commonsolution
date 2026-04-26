using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowNextStepGroup
    {
        public string Title { get; set; } = default!;
        public string Description { get; set; } = default!;
        public IReadOnlyList<WorkflowNextStep> Steps { get; set; } = Array.Empty<WorkflowNextStep>();
    }
}
