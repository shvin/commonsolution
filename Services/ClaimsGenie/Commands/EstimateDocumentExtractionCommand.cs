using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentAI.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Commands
{
    public class EstimateDocumentExtractionCommand: AzureDocumentExtractionBaseCommand
    {
        public EstimateDocumentExtractionCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, string stepDescription
            , IDocumentExtractionStrategyFactory strategyFactory
            , IWorkflowAuditService auditService 
            , IStorageService blobStorageService
            , IAIExecutionContextAccessor aiContextAccessor)
        : base(saaSTenantId, target, workflowExecutionId, stepDescription, strategyFactory, auditService, blobStorageService, aiContextAccessor) { }

        protected override string ExtractedTextContextKey => "EstimateExtractedText";
        protected override string ExtractedTextBlobNameContextKey => "EstimateExtractedTextBlobName";
    }
}
