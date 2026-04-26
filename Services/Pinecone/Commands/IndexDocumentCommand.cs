using CS.Base.Utilities;
using CS.Infra.Pinecone;
using CS.Services.LegalGenie.Commands;
using CS.Services.WorkflowEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Pinecone.Commands
{
    public class IndexDocumentCommand : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly PineconeRagService _pineconeRagService;
        private readonly string _entityPublicId;
        private string _retrievedChunksText;
        private int _retrievedChunksCount;
        private readonly string _stepDescription;
        private bool _isReady;
        private string _status;
        private int _attempts;
        public IndexDocumentCommand(
            string saaSTenantId, string workflowExecutionId
            , string entityPublicId, string stepDescription
            , IWorkflowAuditService workflowAuditService
            , PineconeRagService pineconeRagService
            ) : base(saaSTenantId, workflowExecutionId, workflowAuditService)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _stepDescription = stepDescription;
            _entityPublicId = entityPublicId;
            _pineconeRagService = pineconeRagService;
            _retrievedChunksText = string.Empty;
            _retrievedChunksCount = 0;
            _isReady = true;
            _status = string.Empty;
            _attempts = 0;
        }
        public override string Name => nameof(IndexDocumentCommand);
        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            string extractedText = context.Get<string>("ExtractedText");
            var chunks = _pineconeRagService.ChunkDocument(extractedText);

            await _pineconeRagService.UploadChunksAsync(chunks, _entityPublicId);

            /*(bool isReady, string status, int attempts) = await _pineconeRagService.WaitForIndexReadinessAsync(
                documentId: _entityPublicId,
                query: Pinecone.Utilities.PineconeQueries.IndexReadinessQuery);
            
            _isReady = isReady;
            _status = status;
            _attempts = attempts;*/
        }
        protected override async Task AfterExecute(WorkflowContext context, CommandResult result)
        {
            if (_isReady)
                result.Message = $"" +
                    $"After {_attempts} attempts, " +
                    /*$"Indexing status: {_isReady}. " +*/
                    $"Status: {SnippetHelper.GetSnippetWithStartAndEnd(_status)}";
            else
                result.Message = $"" +
                    $"After {_attempts} attempts, " +
                    /*$"Indexing status: {_isReady}. " +*/
                    $"Status: {_status}";
            await base.AfterExecute(context, result);
        }
    }
}
