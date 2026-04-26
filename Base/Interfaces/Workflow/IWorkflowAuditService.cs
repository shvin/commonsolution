using CS.Base.Domain.Workflow;
using CS.Base.Domain.WorkflowEngine;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowAuditService
    {
        Task<(string rowKey, string publicId)> CreateWorkflowExecutionAsync(string saaSTenantId, string createdBy, string referenceId, string targetEntityType, string targetEntityId, WorkflowType workflowType, string description, int totalSteps, string payload);
        Task<CreateWorkflowExecutionResult> CreateWorkflowAsync(string saaSTenantId, string createdBy, string referenceId, string targetEntityType, string targetEntityId, WorkflowType workflowType, string description, int totalSteps, string payload);
        Task UpdateWorkflowCompletionAsync(string saaSTenantId, string workflowExecutionPublicKey, bool success, string? errorMessage, int retries);
        Task<List<WorkflowStep>> GetWorkflowSteps(string saaSTenantId, string workflowExecutionPublicId);
        //Task<List<WorkflowStep>> GetWorkflowStepsByExecutionID(string saaSTenantId, string workflowExecutionId);
        Task<WorkflowDefinition> GetWorkflowDefinitionAsync(string saaSTenantId, string workflowExecutionPublicId);
        Task<WorkflowStep> GetWorkflowStep(string saaSTenantId, string stepPublicId);
        Task<WorkflowStep> GetWorkflowStepByStepName(string saaSTenantId, string stepName);
        Task<WorkflowStep> GetWorkflowStepByWorkflowExecutionPublicId(string saaSTenantId, string workflowExecutionPublicid, string stepName); 
        Task LogCommandResultAsync(string saaSTenantId, string workflowExecutionId, CommandResult result);
        Task<List<WorkflowStepViewModel>> GetWorkflowProgress(string saaSTenantId, string workflowExecutionPublicId);
        Task<List<WorkflowExecutionViewModel>> GetWorkflowExecutionsWithStepsAsync(string tenantId, string referenceId, string targetEntityId, string? workflowPublicId, WorkflowType? workflowType);
        Task MarkStepRunningAsync(string saaSTenantId, string workflowStepPublicKey);
        Task MarkStepCompletedAsync(string saaSTenantId, string workflowStepPublicKey);
        Task MarkStepFailedAsync(string saaSTenantId, string workflowStepPublicKey);
        Task MarkStepAbandonedAsync(string saaSTenantId, string workflowStepPublicKey);
        Task<IEnumerable<WorkflowExecutionDto>> GetActiveWorkflows(string saaSTenantId, string entityType, WorkflowType workflowType);

        // ---------------- NEW: FAILURE INBOX ----------------

        // Record a failure (used by WorkflowFailureHandler)
        Task<string> RecordWorkflowFailureAsync(
            string saaSTenantId,
            RecordWorkflowFailureRequestDto entity);

        // INTERNAL: Query failures for Claim / Case / Document
        Task<List<WorkflowFailureInboxDto>> GetFailuresAsync(
            string saaSTenantId,
            WorkflowFailureQuery query);

        // PARTNER: Pull pending failures
        Task<List<PartnerWorkflowFailureDto>> GetPartnerFailuresAsync(
            string saaSTenantId,
            PartnerFailureQuery query);

        // Lifecycle actions
        Task MarkFailureSeenAsync(string saaSTenantId, string failurePublicId);
        Task AcknowledgeFailureAsync(string saaSTenantId, string failurePublicId);
        Task ResolveFailureAsync(string saaSTenantId, string failurePublicId);
        
        // NEW methods used by WorkflowEngine
        Task InitializeWorkflowExecutionAsync(
            string tenantId,
            string workflowExecutionPublicId,
            int totalSteps);

        Task MarkWorkflowStepSucceededAsync(
            string tenantId,
            string workflowExecutionPublicId,
            string stepName,
            string stepPublicId,
            int stepOrder);

        Task MarkWorkflowFailedAsync(
            string tenantId,
            string workflowExecutionPublicId,
            string failedStepName,
            string failedStepPublicId,
            int failedStepOrder,
            string errorMessage,
            WorkflowExecutionOutcome outcome);

        Task MarkWorkflowCompletedAsync(
            string tenantId,
            string workflowExecutionPublicId,
            WorkflowExecutionOutcome outcome);

        Task MarkDispatchFailureAsync(
                string workflowExecutionPublicId,
                WorkflowErrorType errorType,
                string errorMessage);

        Task<WorkflowExecutionDto> GetTargetEntityDetailsAsync(string workflowExecutionPublicId);
    }
}
