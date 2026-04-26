using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Services.Workflow.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Mappings
{
    public static class WorkflowExecutionMappings
    {
        public static WorkflowExecutionDto ToDto(this WorkflowExecutionEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            return new WorkflowExecutionDto
            {
                SaaSTenantId = entity.SaaSTenantId,
                PublicId = entity.PublicId,
                Type = entity.Type,
                TargetEntityType = entity.TargetEntityType,
                TargetEntityId = entity.TargetEntityId,
                IsProcessed = entity.IsProcessed,
                IsSuccessful = entity.IsSuccessful,
                TotalSteps = entity.TotalSteps,
                CompletedStepCount  = entity.CompletedStepCount,
                LastSuccessfulStepName = entity.LastSuccessfulStepName,
                FailedStepName = entity.FailedStepName,
                Outcome = entity.Outcome
    };
        }
    }
}
