using CS.Base.Entities.Common;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Models
{
    public class WorkflowExecutionStepLogEntity : BaseTableEntity
    {
        public string SaaSTenantId { get; set; } = default!;
        public string PublicId { get; set; }
        public string WorkflowExecutionPublicId { get; set; }
        public string WorkflowExecutionStepPublicId { get; set; }
        public string Message { get; set; } = string.Empty;
        public string InputOuput { get; set; } = string.Empty;
        
        public string? CommandName { get; set; }
        public string Description { get; set; } = default!;
        
        public string Level { get; set; } = "Info"; // Info / Warning / Error
        public bool Success { get; set; }
        public string? Severity { get; set; } // Optional fine-grain level
        public string? ExceptionMessage { get; set; }
        public string? ExceptionInnerException { get; set; }
        public string? ExceptionStackTrace { get; set; }

        public static WorkflowExecutionStepLogEntity CreateNew(string saaSTenantId, string workflowExecutionPublicId, string workflowExecutionStepPublicId)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("WFL");

            var entity = new WorkflowExecutionStepLogEntity
            {
                PublicId = publicId,
                WorkflowExecutionPublicId = workflowExecutionPublicId,
                WorkflowExecutionStepPublicId = workflowExecutionStepPublicId,
                CreatedOn = DateTime.UtcNow, // ✅ Utc
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
