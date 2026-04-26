using CS.Base.Enums;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Workflow
{
    public sealed class LegalCaseDiaryEntryWorkflowStatusHandler: IWorkflowTargetStatusHandler
    {
        public string Name => "LegalCaseDiaryEntryWorkflowStatusHandler";
        public string TargetEntityType => "LegalCaseDiaryEntry"; 

        private readonly ILegalCaseService _legalCaseService;

        public LegalCaseDiaryEntryWorkflowStatusHandler(ILegalCaseService legalCaseService)
        {
            _legalCaseService = legalCaseService;
        }

        public async Task MarkQueuedAsync(string tenantId, string caseId)
        {
            //await _legalCaseService.UpdateSetupStatusAsync(tenantId, caseId, CaseSetupWorkflowStatus.Queued, "QProcessor", "");
        }

        public async Task MarkWorkflowStartedAsync(string tenantId, string caseId)
        {
            //await _legalCaseService.UpdateSetupStatusAsync(tenantId, caseId, CaseSetupWorkflowStatus.InProgress, "QProcessor", "");
        }

        public async Task MarkProcessorErrorAsync(string tenantId, string caseId, string error)
        {
            //await _legalCaseService.UpdateSetupStatusAsync(tenantId, caseId, CaseSetupWorkflowStatus.Failed, "QProcessor", error);
        }

        public async Task MarkWorkflowCompletedAsync(string tenantId, string targetEntityId)
        {
            //throw new NotImplementedException();
        }
    }
}
