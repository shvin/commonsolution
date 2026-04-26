using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowNextStep
    {
        public string Code { get; set; } = default!;     // e.g. REQUEST_MISSING_FIELDS
        /*public string Title { get; set; } = default!;    // Short UI label
        public string Description { get; set; } = default!;*/
        public NextStepSeverity Severity { get; set; }   // Info / Warning / Blocking
        public NextStepAction Action { get; set; }       // What the user/system can do
        public string ActionDescription { get; set; } = default!;
    }
}
