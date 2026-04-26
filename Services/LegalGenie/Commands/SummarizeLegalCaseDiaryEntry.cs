using CS.Base.Domain.Case;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;
/*using CS.Infra.AzureAISearch.Client;
using CS.Infra.AzureAISearch.Indexes;
using CS.Infra.AzureAISearch.Interfaces;*/
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infra.Pinecone;
using CS.Services.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Commands
{
    public class SummarizeLegalCaseDiaryEntry : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly ILegalCaseService _legalCaseService;
        private readonly string _entityPublicId;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public SummarizeLegalCaseDiaryEntry(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , ILegalCaseService legalCaseService
            , IOpenAILegalCaseClient openAILegalCaseClient
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _legalCaseService = legalCaseService;
            _openAILegalCaseClient = openAILegalCaseClient;
            _aiContextAccessor = aiContextAccessor;
        }

        public override string Name => nameof(SummarizeLegalCaseDiaryEntry);

        public override string Description => nameof(SummarizeLegalCaseDiaryEntry);

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            var content = context.Get<string>("Content");
            var diaryEntryRowKey = context.Get<string>("DiaryEntryRowKey");

            DiaryEntryAISummaryDTO deAISummaryDTO = 
                await _openAILegalCaseClient.SummarizeDiaryEntryAsync(content);

            await _legalCaseService.UpdateDiaryEntrySummaryAsync(
                _saaSTenantId, diaryEntryRowKey, deAISummaryDTO);
        }
    }
}
