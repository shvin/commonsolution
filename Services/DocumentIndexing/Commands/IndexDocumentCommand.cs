using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentIndexing;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentIndexing.Factory;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentIndexing.Commands
{
    public class IndexDocumentCommand : BaseCommand
    {
        private readonly IndexingStrategyFactory _indexingStrategyFactory;
        private readonly ILegalCaseService _legalCaseService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly string _entityPublicId;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;

        public IndexDocumentCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService, string entityPublicId,
            IndexingStrategyFactory indexingStrategyFactory, ILegalCaseService legalCaseService, IAIExecutionContextAccessor aiContextAccessor)
            : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _indexingStrategyFactory = indexingStrategyFactory;
            _blobStorageService = blobStorageService;
            _legalCaseService = legalCaseService;
            _saaSTenantId = saaSTenantId;
            _entityPublicId = entityPublicId;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(IndexDocumentCommand);

        public override string Description => "Index document for downstream querying.";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                var caseDocumentPublicId = context.Get<string>("CaseDocumentPublicId");
                var blobPath = context.Get<string>("BlobPath");
                blobPath = string.Concat(blobPath, "/splits");
                var fileName = context.Get<string>("BlobFileName");

                var filesToIndex = context.Get<ConcurrentBag<PageExtractionResult>>("ExtractionResults");

                var pagesToIndex = context.Get<List<DocumentPage>>("ExtractedPages");

                if (pagesToIndex == null || pagesToIndex.Count == 0)
                {
                    throw new DocumentIndexingFailedException(
                        "No extracted pages available for indexing");
                }

                IndexDocumentRequest request = new IndexDocumentRequest
                {
                    EntityId = _entityPublicId,
                    Provider = "Pinecone",
                    FileName = fileName,
                    DocumentPages = pagesToIndex
                };

                // Select strategy
                var strategy = _indexingStrategyFactory.Resolve(request);

                var result = await strategy.IndexAsync(request);

                if (!result.Success)
                {
                    throw new DocumentIndexingFailedException(
                        result.ErrorMessage ?? "Indexing failed");
                }

                if (!string.IsNullOrEmpty(caseDocumentPublicId))
                {
                    await _legalCaseService.SetDocumentToIndexedAsync(
                        _saaSTenantId,
                        _entityPublicId,
                        caseDocumentPublicId);
                }
            }
            catch (Exception ex)
            {
                throw new DocumentIndexingFailedException(
                    "Unexpected error while indexing document",
                    ex);
            }
        }
    }
}