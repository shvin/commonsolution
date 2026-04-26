using CS.Base.Common;
using CS.Base.Domain.Case;
using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Exceptions;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infra.Pinecone;
using CS.Services.DocumentIndexing;
using CS.Services.LegalGenie.Exceptions;
using Microsoft.Graph.DeviceManagement.DeviceConfigurations.Item.GetOmaSettingPlainTextValueWithSecretReferenceValueId;
using Microsoft.Graph.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Commands
{
    public class SetCaseDocumentToIndexed : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly ILegalCaseService _legalCaseService;
        private readonly PineconeRagService _pineconeRagService;
        private readonly IStorageService _blobStorageService;
        private readonly string _entityPublicId;
        private string _retrievedChunksText;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public SetCaseDocumentToIndexed(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , ILegalCaseService legalCaseService
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _legalCaseService = legalCaseService;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(SetCaseDocumentToIndexed);
        public override string Description => nameof(SetCaseDocumentToIndexed);
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                string documentPublicId = context.Get<string>("DocumentPublicId");

                await _legalCaseService.SetDocumentToIndexedAsync(
                        _saaSTenantId,
                        _entityPublicId,
                        documentPublicId);
            }
            catch (Exception ex)
            {
                throw new Exception(
                    "Unexpected error while setting case document to Indexed",
                    ex);
            }
        }
    }
}
