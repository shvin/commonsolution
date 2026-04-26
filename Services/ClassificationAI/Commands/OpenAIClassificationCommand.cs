using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.OpenAI.Exceptions;
using CS.Infra.OpenAI.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClassificationAI.Commands
{
    public class OpenAIClassificationCommand : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly string _stepDescription;
        private readonly string _entityPublicId;
        private readonly IOpenAIEmbeddingClient _openAIEmbeddingClient;
        private readonly IOpenAIClassificationClient _openAIClassificationClient;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public OpenAIClassificationCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string stepDescription
            , string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , IOpenAIClassificationClient openAIClassificationClient
            , IAIExecutionContextAccessor aiContextAccessor)
        : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _stepDescription = stepDescription;
            _workflowExecutionId = workflowExecutionId;
            _openAIClassificationClient = openAIClassificationClient;
            _entityPublicId = entityPublicId;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(OpenAIClassificationCommand);

        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                var orderedPages = context.Get<List<DocumentPage>>("ExtractedPages");
                string extractedText = string.Join(Environment.NewLine, orderedPages.Take(10).Select(p => p.Text));

                DocumentClassificationResult documentClassificationResult =
                    await _openAIClassificationClient.ClassifyDocumentAsync(extractedText);

                context.Set("DocumentClassificationResult", documentClassificationResult);

                Console.WriteLine($"Doc type is: {documentClassificationResult.category} / {documentClassificationResult.subtype}");
            }
            catch (Exception ex)
            {
                throw new Exception(
                    "Error classifying document",
                    ex);
            }
        }
    }
}
