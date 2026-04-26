using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Models
{
    public class WorkflowExecutionStepEntity : BaseTableEntity
    {
        public string SaaSTenantId { get; set; } = default!;
        public string PublicId { get; set; }
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public int StepOrder { get; set; }
        public string StepName { get; set; } = default!;

        public string CommandName { get; set; } = default!;


        // From JSON workflow definition
        public string InputsJson { get; set; } = default!;

        // State tracking
        public string Status { get; set; } = "Queued";
        // Pending, Running, Completed, Failed

        /*public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }*/

        /*public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; } = 0;*/

        public static WorkflowExecutionStepEntity CreateNew(
            string tenantId,
            string workflowExecId,
            string stepName,
            string command,
            int order,
            string inputsJson)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("WSX");

            var entity = new WorkflowExecutionStepEntity
            {
                SaaSTenantId = tenantId,
                PublicId = publicId,
                WorkflowExecutionPublicId = workflowExecId,
                StepName = stepName,
                /*CommandName = command,*/
                StepOrder = order,
                InputsJson = inputsJson,
                /*Status = "Pending",
                CreatedOn = DateTime.UtcNow*/
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: tenantId, publicId: publicId);
            return entity;
        }
    }
}
