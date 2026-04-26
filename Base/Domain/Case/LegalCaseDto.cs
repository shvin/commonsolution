using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class LegalCaseDto
    {
        public string PublicId { get; set; } = default!;
        public CaseSource Source { get; set; } = default!;
        public string SourceLabel { get; set; } = default!;
        public string SourceDocument { get; set; } = default!;

        public CaseUIStatus CaseUIStatus { get; set; }
        public string CaseUIStatusLabel { get; set; }

        public CaseSetupWorkflowStatus CaseSetupWorkflowStatus { get; set; }
        public string CaseSetupWorkflowStatusLabel { get; set; }

        public CaseLifecycleStatus CaseLifecycleStatus { get; set; }
        public string CaseLifecycleStatusLabel { get; set; } = default!;

        public CaseProceduralStage CaseProceduralStage { get; set; }
        public string CaseProceduralStageLabel { get; set; } = default!;
        
        public string CaseTitle { get; set; } = default!;
        public string CauseTitle { get; set; } = default!;
        public string CaseNumber { get; set; } = default!;
        public string CourtName { get; set; } = default!;
        public string JudgeName { get; set; } = default!;
        public DateTime CreatedOn { get; set; } = default!;
        public IReadOnlyList<WorkflowNextStepGroup> NextSteps { get; set; } = new List<WorkflowNextStepGroup>();
        public List<LegalCaseAttachmentDto> Attachments { get; set; } = new List<LegalCaseAttachmentDto>();

        // 👇 Lightweight projection
        public CaseWorkflowSummaryDto? SetupWorkflow { get; set; }

    }
}
