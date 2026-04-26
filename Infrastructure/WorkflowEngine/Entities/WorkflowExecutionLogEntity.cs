using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces;
using CS.Infrastructure.AzureTableStorage.Entities;

namespace CS.Infra.WorkflowEngine.Entities
{
    public class WorkflowExecutionLogEntity : BaseTableEntity
    {
        public string TenantId { get; set; } = default!;
        public string WorkflowExecutionId { get; set; } = default!; // RowKey of parent

        public string Message { get; set; } = string.Empty;
        public string? CommandName { get; set; }
        public string Level { get; set; } = "Info";
        public bool Success { get; set; } = true;

        public string? Severity { get; set; }
        public string? ExceptionMessage { get; set; }
        public string? ExceptionStackTrace { get; set; }

        public void Initialize(string tenantId, string workflowExecutionId)
        {
            SetKeys(tenantId, GenerateRowKey("log")); // PartitionKey = tenantId
            TenantId = tenantId; // Redundant but useful
            WorkflowExecutionId = workflowExecutionId; // Use as a foreign key
        }
    }
}
