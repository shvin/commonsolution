using CS.Base.Domain.Claim;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Interfaces;
using CS.Services.ClaimsGenie.Entities;
using CS.Services.ClaimsGenie.Interfaces;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Commands
{
    public class CalculateClaimMetrics : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAIExtractFNOLClient _openAIExtractFNOLClient;
        private readonly IClaimService _claimService;
        private readonly string _entityPublicId;
        private readonly string _stepDescription; 

        public CalculateClaimMetrics(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string entityPublicId, string stepDescription
            , IWorkflowAuditService workflowAuditService
            , IOpenAIExtractFNOLClient openAIExtractFNOLClient
            , IClaimService claimService
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _stepDescription = stepDescription;
            _openAIExtractFNOLClient = openAIExtractFNOLClient;
            _claimService = claimService;
        }
        public override string Name => nameof(CalculateClaimMetrics);
        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            string claimText = context.Get<string>("ClaimText");
            Dictionary<string, object> metricSchemas = context.Get<Dictionary<string, object>>("MetricSchemas");

            ClaimScore claimScore = await _openAIExtractFNOLClient.CalculateClaimMetricsAsync(claimText, metricSchemas);

            context.Set("ClaimScore", claimScore);
        }
    }
}
