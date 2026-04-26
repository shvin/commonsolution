using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class CommandResult
    {
        public string CommandName { get; set; }
        public string CommandDescription { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
        public Exception Exception { get; set; }
        public int AttemptCount { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        /*public int WorkflowExecutionId { get; set; }*/

        public string? WorkflowExecutionStepPublicId { get; set; }
    }
}
