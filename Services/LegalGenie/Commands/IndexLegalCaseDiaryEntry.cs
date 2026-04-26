using CS.Base.Domain.Case;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureAISearch.Client;
using CS.Infra.AzureAISearch.Indexes;
using CS.Infra.AzureAISearch.Interfaces;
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
    public class IndexLegalCaseDiaryEntry: BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly ILegalCaseService _legalCaseService;
        private readonly string _entityPublicId;
        private readonly PineconeRagService _pineconeRagService;
        private readonly AzureSearchIndexBuilder _azureSearchIndexBuilder;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public IndexLegalCaseDiaryEntry(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , ILegalCaseService legalCaseService
            , PineconeRagService pineconeRagService
            , AzureSearchIndexBuilder azureSearchIndexBuilder
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _legalCaseService = legalCaseService;
            _pineconeRagService = pineconeRagService;
            _azureSearchIndexBuilder = azureSearchIndexBuilder;
            _aiContextAccessor = aiContextAccessor;
        }

        public override string Name => nameof(IndexLegalCaseDiaryEntry);

        public override string Description => nameof(IndexLegalCaseDiaryEntry);

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            var content = context.Get<string>("Content");
            var casePublicId = context.Get<string>("CasePublicId");
            var diaryEntryRowKey = context.Get<string>("DiaryEntryRowKey");
            var diaryEntryPublicId = context.Get<string>("DiaryEntryPublicId");

            var embedding = await _pineconeRagService.GetEmbeddingAsync(content);

            await _azureSearchIndexBuilder.UploadDocumentsAsync("legalcasediary-index", new[]
            {
                new
                {
                    entryId = diaryEntryRowKey,
                    tenantId = _saaSTenantId,
                    legalCaseId = casePublicId,
                    createdOn = DateTime.UtcNow,
                    updatedOn = DateTime.UtcNow,
                    content = content,
                    embedding = embedding
                }
            });
        }
    }
}
