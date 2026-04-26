using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.WorkflowEngine
{
    public class WorkflowExecutionViewModel
    {
        public string PublicId { get; set; }
        public string Type { get; set; }
        public string ReferenceId { get; set; } = null!;
        public string TargetEntityType { get; set; } = null!;
        public string TargetEntityId { get; set; } = null!;
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
        public int AllowedRetries { get; set; } = 3;
        public int CompletedRetries { get; set; } = 0;
        public bool IsProcessed { get; set; } = false;
        public bool IsSuccessful { get; set; } = false;
        public string? LastWorkflowStep { get; set; }
        public string? ErrorType { get; set; }
        public int TotalSteps { get; set; } = 0;
        public int CompletedSteps { get; set; } = 0;
        public double TotalDuration { get; set; } = 0.0;
        public string? StepsStatus { get; set; } = null!;
        public List<WorkflowStepViewModel> Steps { get; set; } = new();
    }
}
