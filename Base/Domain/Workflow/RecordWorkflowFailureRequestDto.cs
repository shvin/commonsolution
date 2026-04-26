using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class RecordWorkflowFailureRequestDto
    {
        // Audience & routing
        public FailureAudience Audience { get; set; }
        public string? PartnerId { get; set; }

        // Target entity
        public string TargetEntityType { get; set; } = default!;
        public string TargetEntityPublicId { get; set; } = default!;

        // Workflow trace
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string StepName { get; set; } = default!;

        // Failure semantics
        public string FailureCode { get; set; } = default!;
        public string FailureMessage { get; set; } = default!;

        // Optional metadata
        public IDictionary<string, string>? Metadata { get; set; }
    }
}
