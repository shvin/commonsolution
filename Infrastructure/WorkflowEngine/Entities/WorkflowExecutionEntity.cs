using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces;
using CS.Infrastructure.AzureTableStorage.Entities;

namespace CS.Infra.WorkflowEngine.Entities
{
    public class WorkflowExecutionEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        public string TenantId { get; set; } = default!;

        public string Type { get; set; } = default!; // Convert enum to string if needed

        public string TargetEntityType { get; set; } = default!;
        public string TargetEntityId { get; set; } = default!;

        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }

        public int AllowedRetries { get; set; } = 3;
        public int CompletedRetries { get; set; } = 0;

        public bool IsProcessed { get; set; } = false;
        public bool IsSuccessful { get; set; } = false;

        public string? LastWorkflowStep { get; set; }
        public string? ErrorType { get; set; }

        public string? Payload { get; set; }

        public void Initialize(string tenantId)
        {
            var rowKey = GenerateRowKey("workflow");
            SetKeys(tenantId, rowKey); // PartitionKey = tenantId, RowKey = workflow-{...}
            PublicId = rowKey;
        }
    }
}
