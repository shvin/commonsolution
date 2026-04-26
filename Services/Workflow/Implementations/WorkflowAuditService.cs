using CS.Base.Entities.Workflow;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Workflow.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.WorkflowEngine;
using System.Text.RegularExpressions;
using CS.Base.Enums;
using Newtonsoft.Json;
using WorkflowExecutionStepLogEntity = CS.Services.Workflow.Models.WorkflowExecutionStepLogEntity;
using CS.Base.Interfaces.Workflow;
using CS.Base.Domain.Workflow;
using iText.Layout.Element;
using CS.Services.Workflow.Mappings;

namespace CS.Services.Workflow
{
    public class WorkflowAuditService : IWorkflowAuditService
    {
        private readonly ILogger<WorkflowAuditService> _logger;
        private readonly IEntityService<WorkflowExecutionEntity> _workflowService;
        private readonly IEntityService<WorkflowExecutionStepLogEntity> _workflowLogService;
        private readonly IEntityService<WorkflowExecutionStepEntity> _workflowStepExecutionService;
        private readonly IEntityService<WorkflowFailureInboxEntity> _workflowFailureInboxEntityService;
        public WorkflowAuditService(
            IEntityService<WorkflowExecutionStepEntity> workflowStepExecutionService
            , IEntityService<WorkflowExecutionEntity> workflowService
            , IEntityService<WorkflowExecutionStepLogEntity> workflowLogService
            , IEntityService<WorkflowFailureInboxEntity> workflowFailureInboxEntityService)
        {
            _workflowService = workflowService;
            _workflowLogService = workflowLogService;
            _workflowStepExecutionService = workflowStepExecutionService;
            _workflowFailureInboxEntityService = workflowFailureInboxEntityService;
        }
        public async Task<(string rowKey, string publicId)> CreateWorkflowExecutionAsync(
            string saaSTenantId, string createdBy, string referenceId,
            string targetEntityType, string targetEntityId, 
            WorkflowType workflowType, string description, int totalSteps, string payload)
        {
            var wkFlow = WorkflowExecutionEntity.CreateNew(saaSTenantId, createdBy, targetEntityType, targetEntityId);

            wkFlow.ReferenceId = referenceId;
            wkFlow.Payload = payload;
            wkFlow.Type = workflowType;
            wkFlow.Description = description;
            wkFlow.TotalSteps = totalSteps;

            var result = await _workflowService.UpsertAsync(wkFlow);

            WorkflowDefinition wfDef = JsonConvert.DeserializeObject<WorkflowDefinition>(payload);

            int index = 0;

            foreach (WorkflowDefinitionStep wfStep in wfDef.Steps)
            {
                index++;
                var step =
                    WorkflowExecutionStepEntity.CreateNew(
                        saaSTenantId, wkFlow.PublicId, 
                        wfStep.Name, wfStep.Command, index, JsonConvert.SerializeObject(wfStep.Inputs));
                var newStep = await _workflowStepExecutionService.UpsertAsync(step);                
            }

            return (rowKey: result.Entity.RowKey, publicId: result.Entity.PublicId);
        }
        public async Task<CreateWorkflowExecutionResult> CreateWorkflowAsync(
            string saaSTenantId, string createdBy, string referenceId,
            string targetEntityType, string targetEntityId,
            WorkflowType workflowType, string description, int totalSteps, string payload)
        {
            // Create WorkflowExecution entry
            var wkFlow = 
                WorkflowExecutionEntity.CreateNew(
                    saaSTenantId, createdBy, targetEntityType, targetEntityId);

            wkFlow.ReferenceId = referenceId;
            wkFlow.Payload = payload;
            wkFlow.Type = workflowType;
            wkFlow.Description = description;
            wkFlow.TotalSteps = totalSteps;

            // Save the workflow execution
            var result = await _workflowService.UpsertAsync(wkFlow);

            // Deserialize workflow definition
            WorkflowDefinition wfDef = JsonConvert.DeserializeObject<WorkflowDefinition>(payload);

            // Will be returned to caller
            var createdSteps = new List<WorkflowStep>();

            int index = 0;

            foreach (WorkflowDefinitionStep wfStep in wfDef.Steps)
            {
                index++;
                // Create WorkflowExecutionStep entity
                var stepEntity =
                    WorkflowExecutionStepEntity.CreateNew(
                        saaSTenantId, wkFlow.PublicId,
                        wfStep.Name, wfStep.Command, index, JsonConvert.SerializeObject(wfStep.Inputs));
                
                var savedStep = await _workflowStepExecutionService.UpsertAsync(stepEntity);

                // Convert DB entity → API DTO
                createdSteps.Add(new WorkflowStep
                {
                    PublicId = savedStep.Entity.PublicId,
                    WorkflowExecutionPublicId = wkFlow.PublicId,
                    StepName = savedStep.Entity.StepName,
                    StepOrder = savedStep.Entity.StepOrder,
                    InputsJson = savedStep.Entity.InputsJson,
                    Status = savedStep.Entity.Status,
                    CreatedAt = savedStep.Entity.CreatedOn,
                    CompletedAt = savedStep.Entity.UpdatedOn
                });
            }

            return new CreateWorkflowExecutionResult(
                RowKey: result.Entity.RowKey, 
                PublicId: result.Entity.PublicId, Steps: createdSteps);
        }
        public async Task<IEnumerable<WorkflowExecutionEntity>> GetWorkflowInstancesAsync(string saaSTenantId, WorkflowType workflowType)
        {
            IEnumerable<WorkflowExecutionEntity> wkfInstances = 
                await _workflowService.QueryAsync(
                    saaSTenantId, r => r.Type == workflowType);
            
            return wkfInstances;
        }
        public async Task MarkStepRunningAsync(string saaSTenantId, string workflowStepPublicKey)
        {
            // Step 1: Retrieve the existing log entry
            // ✅ Use tenant-aware query
            var existingSteps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == workflowStepPublicKey
            );

            var existingStep = existingSteps.FirstOrDefault();
            if (existingStep == null)
                throw new InvalidOperationException($"Step not found with PublicId = {workflowStepPublicKey}");

            // Step 2: Modify the log
            existingStep.Status = "InProgress";
            /*existingStep.StartedAt = DateTime.UtcNow;*/
            existingStep.UpdatedOn = DateTime.UtcNow;
            existingStep.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowStepExecutionService.UpsertAsync(existingStep);
        }
        public async Task MarkStepCompletedAsync(string saaSTenantId, string workflowStepPublicKey)
        {
            // Step 1: Retrieve the existing log entry
            // ✅ Use tenant-aware query
            var existingSteps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == workflowStepPublicKey
            );

            var existingStep = existingSteps.FirstOrDefault();
            if (existingStep == null)
                throw new InvalidOperationException($"Step not found with PublicId = {workflowStepPublicKey}");

            // Step 2: Modify the log
            existingStep.Status = "Completed";
            /*existingStep.CompletedAt = DateTime.UtcNow;*/
            existingStep.UpdatedOn = DateTime.UtcNow;
            existingStep.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowStepExecutionService.UpsertAsync(existingStep);
        }
        public async Task MarkStepFailedAsync(string saaSTenantId, string workflowStepPublicKey)
        {
            // Step 1: Retrieve the existing log entry
            // ✅ Use tenant-aware query
            var existingSteps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == workflowStepPublicKey
            );

            var existingStep = existingSteps.FirstOrDefault();
            if (existingStep == null)
                throw new InvalidOperationException($"Step not found with PublicId = {workflowStepPublicKey}");

            // Step 2: Modify the log
            existingStep.Status = "Error";
            /*existingStep.CompletedAt = DateTime.UtcNow;*/
            existingStep.UpdatedOn = DateTime.UtcNow;
            existingStep.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowStepExecutionService.UpsertAsync(existingStep);
        }
        public async Task MarkStepAbandonedAsync(string saaSTenantId, string workflowStepPublicKey)
        {
            // Step 1: Retrieve the existing log entry
            // ✅ Use tenant-aware query
            var existingSteps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == workflowStepPublicKey
            );

            var existingStep = existingSteps.FirstOrDefault();
            if (existingStep == null)
                throw new InvalidOperationException($"Step not found with PublicId = {workflowStepPublicKey}");

            // Step 2: Modify the log
            existingStep.Status = "Abandoned";
            /*existingStep.CompletedAt = DateTime.UtcNow;*/
            existingStep.UpdatedOn = DateTime.UtcNow;
            existingStep.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowStepExecutionService.UpsertAsync(existingStep);
        }
        public async Task UpdateWorkflowCompletionAsync(
            string saaSTenantId, string workflowExecutionPublicKey
            ,bool success, string? errorMessage
            ,int retries)
        {
            // Step 1: Retrieve the existing log entry
            // ✅ Use tenant-aware query
            var existingLogs = await _workflowService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == workflowExecutionPublicKey
            );

            var existingLog = existingLogs.FirstOrDefault();
            if (existingLog == null)
                throw new InvalidOperationException($"Log not found for RowKey = {workflowExecutionPublicKey}");

            // Step 2: Modify the log
            existingLog.IsProcessed = true;
            existingLog.IsSuccessful = success;
            existingLog.UpdatedOn = DateTime.UtcNow;
            existingLog.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowService.UpsertAsync(existingLog);
        }
        /*public async Task<IEnumerable<WorkflowExecutionStepEntity>> GetWorkflowSteps(string saaSTenantId, string workflowExecutionPublicId)
        {
            var execution = await _workflowService.QuerySingleAsync(
                saaSTenantId, x => x.PublicId == workflowExecutionPublicId);

            var steps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId, s => s.WorkflowExecutionPublicId == execution.PublicId);

            return steps.OrderBy(x => x.StepOrder);
        }*/
        public async Task<WorkflowExecutionStepEntity> GetWorkflowStep(string saaSTenantId, string stepPublicId)
        {
            IEnumerable<WorkflowExecutionStepEntity> wkFlowSteps =
                await _workflowStepExecutionService.QueryAsync(
                    tenantId: saaSTenantId,
                    log => log.PublicId == stepPublicId);

            return wkFlowSteps.FirstOrDefault(); //TBD
        }
        public async Task<WorkflowExecutionStepEntity> GetWorkflowStepByStepName(string saaSTenantId, string stepName)
        {
            IEnumerable<WorkflowExecutionStepEntity> wkFlowSteps =
                await _workflowStepExecutionService.QueryAsync(
                    tenantId: saaSTenantId,
                    log => log.StepName == stepName);

            return wkFlowSteps.FirstOrDefault(); //TBD
        }
        public async Task LogCommandResultAsync(
            string saaSTenantId, 
            string workflowExecutionPublicId, CommandResult result)
        {
            var wkfLog = 
                WorkflowExecutionStepLogEntity.CreateNew(
                    saaSTenantId, workflowExecutionPublicId, result.WorkflowExecutionStepPublicId);

            wkfLog.CommandName = result.CommandName;
            wkfLog.Description = result.CommandDescription;
            wkfLog.Message = result.Message;
            wkfLog.Success = result.Success;
            wkfLog.Level = result.Success ? "Info" : "Error";
            wkfLog.ExceptionMessage = result.Exception?.Message;
            wkfLog.ExceptionInnerException = result.Exception?.InnerException?.ToString();
            wkfLog.ExceptionStackTrace = result.Exception?.StackTrace;

            var resultLog = await _workflowLogService.UpsertAsync(wkfLog);
        }
        public async Task<IEnumerable<WorkflowExecutionDto>> GetActiveWorkflows(
            string saaSTenantId, string entityType, WorkflowType workflowType)
        {
            IEnumerable<WorkflowExecutionEntity> wkFlows =
                await _workflowService.QueryAsync(
                    tenantId: saaSTenantId,
                    r => r.TargetEntityType == entityType/* && r.Type == workflowType*/ /*&& !r.IsProcessed*/);

            var dtos = wkFlows.Select(e => e.ToDto()).ToList();

            return dtos;
        }
        public async Task<List<WorkflowStepViewModel>> GetWorkflows(string saaSTenantId, string targetEntityId, WorkflowType workflowType)
        {
            IEnumerable<WorkflowExecutionEntity> wkFlows =
                await _workflowService.QueryAsync(
                    tenantId: saaSTenantId,
                    log => log.TargetEntityId == targetEntityId && log.Type == workflowType);

            var result = new List<WorkflowStepViewModel>();

            foreach(WorkflowExecutionEntity wkFlow in wkFlows)
            {

            }

            return null; //TBD
        }
        public async Task<List<WorkflowStepViewModel>> GetWorkflowProgress(string saaSTenantId, string workflowExecutionPublicId)
        {
            IEnumerable<WorkflowExecutionStepLogEntity> logs = 
                await _workflowLogService.QueryAsync(
                    "TNT-6832CB98-42990B88",
                    log => log.WorkflowExecutionPublicId == "WFE-6839E74E-2C5B4E1C");

            var grouped = logs
                .Where(log => log.CommandName != null)
                .GroupBy(log => log.CommandName)
                .ToList();

            var result = new List<WorkflowStepViewModel>();

            foreach (var group in grouped)
            {
                var commandLogs = group.OrderBy(log => log.CreatedOn).ToList();
                for (int i = 0; i < commandLogs.Count; i++)
                {
                    var startLog = commandLogs[i];
                    if (!startLog.Message.Contains("execution started")) continue;

                    var attemptStr = Regex.Match(startLog.Message, @"Attempts\s*:\s*(\d+)").Groups[1].Value;
                    int attempt = int.TryParse(attemptStr, out var a) ? a : 0;

                    // Find the next matching completed log
                    var completeLog = commandLogs.Skip(i + 1)
                        .FirstOrDefault(x => x.Message.Contains("execution completed") && x.CreatedOn > startLog.CreatedOn);

                    result.Add(new WorkflowStepViewModel
                    {
                        CommandName = group.Key!,
                        Attempt = attempt,
                        StartTime = startLog.CreatedOn,
                        EndTime = completeLog?.CreatedOn
                    });

                    i = completeLog != null ? commandLogs.IndexOf(completeLog) : i;
                }
            }

            return result;
        }
        public async Task<List<WorkflowExecutionViewModel>> GetWorkflowExecutionsWithStepsAsync(
            string tenantId, string referenceId, string targetEntityId, string? workflowPublicId, WorkflowType? workflowType)
        {
            var executions = await _workflowService.QueryAsync(
                tenantId: tenantId,
                predicate: wf => wf.TargetEntityId == targetEntityId 
                                    && (!workflowType.HasValue || wf.Type == workflowType.Value)
                                    && (string.IsNullOrWhiteSpace(workflowPublicId) || wf.PublicId == workflowPublicId)
                                    && (string.IsNullOrWhiteSpace(referenceId) || wf.ReferenceId == referenceId));

            var result = new List<WorkflowExecutionViewModel>();

            foreach (var wf in executions.OrderByDescending(w => w.CreatedOn))
            {
                var stepLogs = await _workflowLogService.QueryAsync(
                    tenantId: tenantId,
                    predicate: log => log.WorkflowExecutionPublicId == wf.PublicId);

                var groupedSteps = stepLogs
                    .GroupBy(log => log.CommandName)
                    .Select(group =>
                    {
                        var attempts = group.ToList();
                        var start = attempts.Min(g => g.Timestamp)?.UtcDateTime ?? DateTime.MinValue;
                        var end = attempts.Where(g => g.Success).Max(g => g.Timestamp)?.UtcDateTime;

                        // Pick latest description (you can also use FirstOrDefault)
                        string? description = attempts
                            .OrderByDescending(l => l.Timestamp)
                            .FirstOrDefault()?.Description ?? $"Executed {group.Key}";

                        return new WorkflowStepViewModel
                        {
                            CommandName = group.Key,
                            Attempt = attempts.Count,
                            StartTime = start,
                            EndTime = end,
                            Description = description
                        };
                    })
                    .ToList();

                int completedSteps = groupedSteps.Count(step => step.IsCompleted);
                double totalDuration = groupedSteps
                    .Where(step => step.Duration.HasValue)
                    .Sum(step => step.Duration.Value.TotalSeconds);

                string stepsStatus = completedSteps == wf.TotalSteps
                    ? "Completed"
                    : completedSteps > 0
                        ? "In Progress"
                        : "Pending";

                var executionVm = new WorkflowExecutionViewModel
                {
                    Type = wf.Type.ToString(),
                    PublicId = wf.PublicId,
                    ReferenceId = wf.ReferenceId,
                    TargetEntityType = wf.TargetEntityType,
                    TargetEntityId = wf.TargetEntityId,
                    IsProcessed = wf.IsProcessed,
                    IsSuccessful = wf.IsSuccessful,
                    TotalSteps = wf.TotalSteps,
                    CompletedSteps = completedSteps,
                    TotalDuration = Math.Round(totalDuration, 2),
                    StepsStatus = stepsStatus,
                    Steps = groupedSteps
                };

                result.Add(executionVm);
            }

            return result;
        }

        public async Task<List<WorkflowStep>> GetWorkflowSteps(string saaSTenantId, string workflowExecutionPublicId)
        {
            List<WorkflowStep> workflowSteps = new();

            var execution = await _workflowService.QuerySingleAsync(
                saaSTenantId, x => x.PublicId == workflowExecutionPublicId);

            var steps = await _workflowStepExecutionService.QueryAsync(
                saaSTenantId, s => s.WorkflowExecutionPublicId == execution.PublicId);

            foreach (WorkflowExecutionStepEntity stepEntity in steps)
            {
                workflowSteps.Add(new WorkflowStep
                {
                    PublicId = stepEntity.PublicId,
                    WorkflowExecutionPublicId = stepEntity.WorkflowExecutionPublicId,
                    StepName = stepEntity.StepName,
                    StepOrder = stepEntity.StepOrder,
                    Status = stepEntity.Status,
                    CreatedAt = stepEntity.CreatedOn,
                    CompletedAt = stepEntity.UpdatedOn
                });
            }

            return workflowSteps;
        }

        Task<WorkflowStep> IWorkflowAuditService.GetWorkflowStep(string saaSTenantId, string stepPublicId)
        {
            throw new NotImplementedException();
        }

        async Task<WorkflowStep> IWorkflowAuditService.GetWorkflowStepByStepName(string saaSTenantId, string stepName)
        {
            IEnumerable<WorkflowExecutionStepEntity> wkFlowSteps =
                await _workflowStepExecutionService.QueryAsync(
                    tenantId: saaSTenantId,
                    log => log.StepName == stepName);

            var step = wkFlowSteps.FirstOrDefault();

            return new WorkflowStep
            {
                PublicId = step.PublicId,
                InputsJson = step.InputsJson,
                StepName = step.StepName
            };
        }
        public async Task<WorkflowStep> GetWorkflowStepByWorkflowExecutionPublicId(string saaSTenantId, string workflowExecutionPublicid, string stepName)
        {
            IEnumerable<WorkflowExecutionStepEntity> wkFlowSteps =
                await _workflowStepExecutionService.QueryAsync(
                    tenantId: saaSTenantId,
                    log => log.WorkflowExecutionPublicId == workflowExecutionPublicid && log.StepName == stepName);

            var step = wkFlowSteps.FirstOrDefault();

            return new WorkflowStep
            {
                WorkflowExecutionPublicId = step.WorkflowExecutionPublicId,
                PublicId = step.PublicId,
                InputsJson = step.InputsJson,
                StepName = step.StepName
            };
        }

        public async Task<string> RecordWorkflowFailureAsync(string tenantId, RecordWorkflowFailureRequestDto request)
        {
            WorkflowFailureInboxEntity entity = WorkflowFailureInboxEntity.CreateNew(tenantId, "system", request.TargetEntityType, request.TargetEntityPublicId, request.WorkflowExecutionPublicId);

            entity.Audience = request.Audience;
            entity.PartnerId = request.PartnerId;
            entity.StepName = request.StepName;
            entity.FailureCode = request.FailureCode;
            entity.FailureMessage = request.FailureMessage;
            entity.OccurredAtUtc = DateTime.UtcNow;
            entity.Status = FailureStatus.Pending;
            

            await _workflowFailureInboxEntityService.UpsertAsync(entity);
            return entity.PublicId;
        }

        public async Task<List<WorkflowFailureInboxDto>> GetFailuresAsync(string saaSTenantId, WorkflowFailureQuery query)
        {
            var results = await _workflowFailureInboxEntityService.QueryAsync(
                saaSTenantId,
                f =>
                    f.Audience == FailureAudience.Internal &&
                    f.TargetEntityType == query.TargetEntityType /*&&
                    f.TargetEntityPublicId == query.TargetEntityPublicId &&
                    (!query.Status.HasValue || f.Status == query.Status)*/); 

            return results
                .OrderByDescending(f => f.OccurredAtUtc)
                .Select(f => new WorkflowFailureInboxDto
                {
                    PublicId = f.PublicId,
                    TargetEntityType = f.TargetEntityType,
                    TargetEntityPublicId = f.TargetEntityPublicId,
                    WorkflowExecutionPublicId = f.WorkflowExecutionPublicId,
                    StepName = f.StepName,
                    FailureCode = f.FailureCode,
                    FailureMessage = f.FailureMessage,
                    OccurredAtUtc = f.OccurredAtUtc,
                    Status = f.Status
                })
                .ToList();
        }


        public Task<List<PartnerWorkflowFailureDto>> GetPartnerFailuresAsync(string saaSTenantId, PartnerFailureQuery query)
        {
            throw new NotImplementedException();
        }

        public async Task MarkFailureSeenAsync(string saaSTenantId, string failurePublicId)
        {
            var entity = await GetFailureOrThrow(saaSTenantId, failurePublicId);

            if (entity.Status == FailureStatus.Pending)
            {
                entity.Status = FailureStatus.Seen;
                await _workflowFailureInboxEntityService.UpsertAsync(entity);
            }
        }

        public async Task AcknowledgeFailureAsync(string saaSTenantId, string failurePublicId)
        {
            var entity = await GetFailureOrThrow(saaSTenantId, failurePublicId);

            if (entity.Status is FailureStatus.Pending or FailureStatus.Seen)
            {
                entity.Status = FailureStatus.Acknowledged;
                entity.DeliveryAttempts++;
                await _workflowFailureInboxEntityService.UpsertAsync(entity);
            }
        }

        public async Task ResolveFailureAsync(string saaSTenantId, string failurePublicId)
        {
            var entity = await GetFailureOrThrow(saaSTenantId, failurePublicId);

            if (entity.Status != FailureStatus.Resolved)
            {
                entity.Status = FailureStatus.Resolved;
                await _workflowFailureInboxEntityService.UpsertAsync(entity);
            }
        }
        private async Task<WorkflowFailureInboxEntity> GetFailureOrThrow(string tenantId, string publicId)
        {
            var entity = await _workflowFailureInboxEntityService.QuerySingleAsync(
                    tenantId, 
                    f=> f.PublicId == publicId);
            if (entity == null)
                throw new InvalidOperationException(
                    $"WorkflowFailureInboxEntity not found. PublicId={publicId}");

            return entity;
        }

        public async Task InitializeWorkflowExecutionAsync(string tenantId, string workflowExecutionPublicId, int totalSteps)
        {
            var existingLog = await GetWorkflowExecutionTupleAsync(tenantId, workflowExecutionPublicId);

            // Step 2: Modify the log
            existingLog.TotalSteps = totalSteps;
            existingLog.Outcome = WorkflowExecutionOutcome.InProgress;
            existingLog.CompletedStepCount = 0;
            existingLog.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowService.UpsertAsync(existingLog);
        }

        public async Task MarkWorkflowStepSucceededAsync(string tenantId, string workflowExecutionPublicId, string stepName, string stepPublicId, int stepOrder)
        {
            var existingLog = await GetWorkflowExecutionTupleAsync(tenantId, workflowExecutionPublicId);

            // Step 2: Modify the log
            existingLog.CompletedStepCount += 1;
            existingLog.LastSuccessfulStepName = stepName;
            existingLog.LastSuccessfulStepPublicId = stepPublicId;
            existingLog.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowService.UpsertAsync(existingLog);
        }

        public async Task MarkWorkflowFailedAsync(string tenantId, string workflowExecutionPublicId, string failedStepName, string failedStepPublicId, int failedStepOrder, string errorMessage, WorkflowExecutionOutcome outcome)
        {
            var existingLog = await GetWorkflowExecutionTupleAsync(tenantId, workflowExecutionPublicId);

            // Step 2: Modify the log
            existingLog.IsProcessed = true;
            existingLog.IsSuccessful = false;
            existingLog.Outcome = outcome;
            existingLog.FailedStepName = failedStepName;
            existingLog.FailedStepPublicId = failedStepPublicId;
            existingLog.FailedStepOrder = failedStepOrder;
            existingLog.ErrorMessage = errorMessage;
            existingLog.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowService.UpsertAsync(existingLog);
        }

        public async Task MarkWorkflowCompletedAsync(string tenantId, string workflowExecutionPublicId, WorkflowExecutionOutcome outcome)
        {
            var existingLog = await GetWorkflowExecutionTupleAsync(tenantId, workflowExecutionPublicId);

            existingLog.IsProcessed = true;
            existingLog.IsSuccessful = true;
            existingLog.Outcome = outcome;
            existingLog.UpdatedBy = "WorkflowAuditService";

            // Step 3: Upsert the modified entity
            await _workflowService.UpsertAsync(existingLog);
        }

        private async Task<WorkflowExecutionEntity> GetWorkflowExecutionTupleAsync(string tenantId, string workflowExecutionPublicId)
        {
            var existingLog = await _workflowService.QuerySingleAsync(
                tenantId,
                log => log.PublicId == workflowExecutionPublicId
            );

            if (existingLog == null)
                throw new InvalidOperationException($"Log not found for RowKey = {workflowExecutionPublicId}");
            
            return existingLog;
        }
        public async Task<WorkflowExecutionDto> GetTargetEntityDetailsAsync(string workflowExecutionPublicId)
        {
            var wfs = await _workflowService.QueryAsync(log => log.PublicId == workflowExecutionPublicId);
            var wf = wfs.FirstOrDefault();

            return new WorkflowExecutionDto
            {
                TargetEntityId = wf.TargetEntityId,
                TargetEntityType = wf.TargetEntityType,
                SaaSTenantId = wf.PartitionKey,
                Rowkey = wf.RowKey
            };
        }
        public async Task MarkDispatchFailureAsync(
            string workflowExecutionPublicId,
            WorkflowErrorType errorType,
            string errorMessage)
        {
            var wfs = await _workflowService.QueryAsync(log => log.PublicId == workflowExecutionPublicId);
            var wf = wfs.FirstOrDefault();

            wf.IsProcessed = true;
            wf.IsSuccessful = false;
            wf.Outcome = WorkflowExecutionOutcome.DispatchFailed;
            wf.ErrorType = errorType.ToString();
            wf.ErrorMessage = errorMessage;
            wf.FailedStepName = "QUEUE_PROCESSOR";

            await _workflowService.UpsertAsync(wf);
        }

        public async Task<WorkflowDefinition> GetWorkflowDefinitionAsync(string saaSTenantId, string workflowExecutionPublicId)
        {
            var wf = 
                await _workflowService.QuerySingleAsync(
                    log => 
                    log.PartitionKey == saaSTenantId && 
                    log.PublicId == workflowExecutionPublicId);

            return JsonConvert.DeserializeObject<WorkflowDefinition>(wf.Payload);
        }
    }
}
