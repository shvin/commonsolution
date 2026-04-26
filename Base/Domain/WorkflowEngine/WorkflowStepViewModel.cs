using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.WorkflowEngine
{
    public class WorkflowStepViewModel
    {
        public string PublicId { get; set; }
        public string StepName { get; set; }
        public string CommandName { get; set; }
        public int StepOrder { get; set; }
        public string Status { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        // Consolidated log/attempt data
        public int Attempt { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Description { get; set; }

        public bool IsCompleted => EndTime != null;

        public TimeSpan? Duration =>
            (StartTime != null && EndTime != null)
            ? EndTime - StartTime
            : null;
    }
}
