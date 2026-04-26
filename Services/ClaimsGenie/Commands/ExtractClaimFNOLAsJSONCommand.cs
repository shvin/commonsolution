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
    public class ExtractClaimFNOLAsJSONCommand : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAIExtractFNOLClient _openAIExtractFNOLClient;
        private readonly IClaimService _claimService;
        private readonly string _entityPublicId;
        private readonly string _stepDescription; 

        public ExtractClaimFNOLAsJSONCommand(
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
        public override string Name => nameof(ExtractClaimFNOLAsJSONCommand);
        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            string extractedText = context.Get<string>("EstimateExtractedText");

            FNOLClaimEntity claim =
                await _openAIExtractFNOLClient.ExtractClaimFromDocumentTextAsync(extractedText);

            //Console.WriteLine($"claim extracted by llm: \n {JsonConvert.SerializeObject(claim)}");

            string claimNumber = _entityPublicId;

            ClaimFNOLEntity claimFnol = await _claimService.UpdateFNOLAsync(
                _saaSTenantId, "system", claimNumber, claim);

            context.Set("ClaimFnol", claimFnol);

            // ✅ Update Workflow Execution Log
            // TODO: Why was this done?
            /*await _workflowAuditService.UpdateWorkflowCompletionAsync(
                saaSTenantId: _saaSTenantId,
                workflowExecutionPublicKey: _workflowExecutionId
                , success: true, errorMessage: "", retries: 1);*/
        }
    }
}
