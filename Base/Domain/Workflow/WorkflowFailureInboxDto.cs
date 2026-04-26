using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowFailureInboxDto
    {
        public string PublicId { get; set; } = default!;

        public string TargetEntityType { get; set; } = default!;
        public string TargetEntityPublicId { get; set; } = default!;

        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string StepName { get; set; } = default!;

        public string FailureCode { get; set; } = default!;
        public string FailureMessage { get; set; } = default!;
        public DateTime OccurredAtUtc { get; set; }

        public FailureStatus Status { get; set; }
    }
}
