using CS.Base.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Workflow
{
    public class WorkflowExecutionLog : BaseEntity
    {
        public string Message { get; set; } = string.Empty;
        public string? CommandName { get; set; }
        public string Level { get; set; } = "Info"; // Info / Warning / Error
        public bool Success { get; set; }
        public string? Severity { get; set; } // Optional fine-grain level
        public string? ExceptionMessage { get; set; }
        public string? ExceptionStackTrace { get; set; }
        
        // FK to WorkflowExecution
        public int WorkflowExecutionId { get; set; }
        public WorkflowExecution? WorkflowExecution { get; set; }
    }
}
