using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.WorkflowEngine
{
    public class WorkflowExecutionDetailViewModel
    {
        public string PublicId { get; set; }
        public string Type { get; set; }
        public string ReferenceId { get; set; }
        public string TargetEntityType { get; set; }
        public string TargetEntityId { get; set; }

        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }
        public bool IsProcessed { get; set; }
        public bool IsSuccessful { get; set; }

        public string StepsStatus { get; set; }
        public double TotalDuration { get; set; }

        public List<WorkflowStepViewModel> Steps { get; set; }
    }
}
