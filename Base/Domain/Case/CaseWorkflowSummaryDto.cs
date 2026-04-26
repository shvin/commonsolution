using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public sealed class CaseWorkflowSummaryDto
    {
        public string WorkflowPublicId { get; set; } = default!;
        public WorkflowType WorkflowType { get; set; }
        public string WorkflowTypeLabel { get; set; } = default!;

        public bool IsProcessed { get; set; }
        public bool IsSuccessful { get; set; }

        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }

        public string StepsStatus { get; set; } = default!; // Pending / In Progress / Completed
        public int CompletedStepCount { get; set; } = 0;

        public string? LastSuccessfulStepName { get; set; }
        public string? LastSuccessfulStepPublicId { get; set; }

        public string? FailedStepName { get; set; }
        public string? FailedStepPublicId { get; set; }

        public int? FailedStepOrder { get; set; }

        public WorkflowExecutionOutcome Outcome { get; set; }
        public string OutcomeLabel { get; set; } = default!;

        public double ProgressPercent =>
            TotalSteps == 0 ? 0 : (CompletedSteps * 100.0 / TotalSteps);
    }
}
