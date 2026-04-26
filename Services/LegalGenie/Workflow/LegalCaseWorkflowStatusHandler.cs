using CS.Base.Enums;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CS.Services.LegalGenie.Workflow
{
    public sealed class LegalCaseWorkflowStatusHandler : IWorkflowTargetStatusHandler
    {
        public string Name => "LegalCaseWorkflowStatusHandler";
        public string TargetEntityType => "LegalCase";

        private readonly ILegalCaseService _legalCaseService;

        public LegalCaseWorkflowStatusHandler(ILegalCaseService legalCaseService)
        {
            _legalCaseService = legalCaseService;
        }

        public async Task MarkQueuedAsync(string tenantId, string casePublicId)
        {
            await _legalCaseService.UpdateSetupStatusAsync(tenantId, casePublicId, CaseSetupWorkflowStatus.Queued, "QProcessor", "");
        }

        public async Task MarkWorkflowStartedAsync(string tenantId, string casePublicId)
        {
            await _legalCaseService.UpdateSetupStatusAsync(tenantId, casePublicId, CaseSetupWorkflowStatus.InProgress, "QProcessor", "");
        }

        public async Task MarkProcessorErrorAsync(string tenantId, string casePublicId, string error)
        {
            await _legalCaseService.UpdateSetupStatusAsync(tenantId, casePublicId, CaseSetupWorkflowStatus.Failed, "QProcessor", error);
        }

        public async Task MarkWorkflowCompletedAsync(string tenantId, string casePublicId)
        {
            await _legalCaseService.UpdateSetupStatusAsync(tenantId, casePublicId, CaseSetupWorkflowStatus.Success, "QProcessor", "");
        }
    }
}
