using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowStep
    {
        public string PublicId { get; set; }
        public string WorkflowExecutionPublicId { get; set; }
        public string StepName { get; set; }
        public string CommandName { get; set; }
        public int StepOrder { get; set; }
        public string InputsJson { get; set; }
        public string Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
