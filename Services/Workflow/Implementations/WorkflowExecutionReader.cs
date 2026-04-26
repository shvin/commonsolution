using CS.Base.Domain.WorkflowEngine;
using CS.Base.Interfaces.Workflow;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Workflow.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Implementations
{
    public class WorkflowExecutionReader : IWorkflowExecutionReader
    {
        private readonly IEntityService<WorkflowExecutionEntity> _workflowService;
        private readonly IEntityService<WorkflowExecutionStepEntity> _stepService;
        private readonly IEntityService<WorkflowExecutionStepLogEntity> _logService;

        public WorkflowExecutionReader(
            IEntityService<WorkflowExecutionEntity> workflowService,
            IEntityService<WorkflowExecutionStepEntity> stepService,
            IEntityService<WorkflowExecutionStepLogEntity> logService)
        {
            _workflowService = workflowService;
            _stepService = stepService;
            _logService = logService;
        }

        public async Task<WorkflowExecutionDetailViewModel?> GetExecutionDetailsAsync(
            string tenantId,
            string workflowExecutionPublicId)
        {
            var steps = await GetExecutionStepsAsync(tenantId, workflowExecutionPublicId);
            if (steps == null || steps.Count == 0)
                return null;

            var execution = await _workflowService.QuerySingleAsync(
                tenantId, x => x.PublicId == workflowExecutionPublicId);

            if (execution == null)
                return null;

            int completedSteps = steps.Count(s => s.IsCompleted);
            double totalDuration = steps
                .Where(s => s.Duration.HasValue)
                .Sum(s => s.Duration.Value.TotalSeconds);

            /*string status =
                completedSteps == execution.TotalSteps ? "Completed"
                : completedSteps > 0 ? "In Progress"
                : "Pending";*/

            string status;

            if (completedSteps == execution.TotalSteps)
            {
                status = "Completed";
            }
            else if (completedSteps > 0)
            {
                status = "In Progress";
            }
            else
            {
                status = "Pending";
            }

            return new WorkflowExecutionDetailViewModel
            {
                PublicId = execution.PublicId,
                Type = execution.Type.ToString(),
                ReferenceId = execution.ReferenceId,
                TargetEntityType = execution.TargetEntityType,
                TargetEntityId = execution.TargetEntityId,
                TotalSteps = execution.TotalSteps,
                IsProcessed = execution.IsProcessed,
                IsSuccessful = execution.IsSuccessful,
                CompletedSteps = completedSteps,
                TotalDuration = Math.Round(totalDuration, 2),
                StepsStatus = (execution.IsProcessed && !execution.IsSuccessful)? "Error": status,/* status,*/
                Steps = steps
            };
        }


        public async Task<List<WorkflowStepViewModel>> GetExecutionStepsAsync(
            string tenantId,
            string workflowExecutionPublicId)
        {
            var execution = await _workflowService.QuerySingleAsync(
                tenantId, x => x.PublicId == workflowExecutionPublicId);

            if (execution == null)
                return new();

            // Query step definitions
            var stepEntities = await _stepService.QueryAsync(
                tenantId, s => s.WorkflowExecutionPublicId == workflowExecutionPublicId);

            // Query logs (attempts)
            var logs = await _logService.QueryAsync(
                tenantId, log => log.WorkflowExecutionPublicId == workflowExecutionPublicId);

            var result = new List<WorkflowStepViewModel>();

            foreach (var step in stepEntities.OrderBy(s => s.StepOrder))
            {
                var stepLogs = logs.Where(l => l.CommandName == step.CommandName)
                                   .OrderBy(l => l.Timestamp)
                                   .ToList();

                DateTime? start = step.CreatedOn;//stepLogs.Min(l => l.Timestamp)?.UtcDateTime;
                DateTime? end = step.UpdatedOn ;//stepLogs.Where(l => l.Success).Max(l => l.Timestamp)?.UtcDateTime;

                string description = stepLogs
                    .OrderBy(l => l.CreatedOn)
                    .FirstOrDefault()?.Description
                    ?? $"{step.CommandName}";

                result.Add(new WorkflowStepViewModel
                {
                    // Step definition data
                    PublicId = step.PublicId,
                    StepName = step.StepName,
                    StepOrder = step.StepOrder,
                    Status = step.Status,
                    CreatedAt = step.CreatedOn,
                    CompletedAt = step.UpdatedOn,

                    // Log data
                    CommandName = step.CommandName,
                    Attempt = stepLogs.Count,
                    StartTime = start,
                    EndTime = end,
                    Description = description
                });
            }

            return result;
        }
    }
}
