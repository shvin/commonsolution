using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Exceptions.Workflow
{
    public abstract class WorkflowException : Exception
    {
        protected WorkflowException(
            string message,
            Exception? innerException,
            WorkflowContext context)
            : base(message, innerException)
        {
            WorkflowExecutionPublicId = context.workflowExecutionPublicId;
            StepName = context.CurrentStepName;

            TargetEntityType = context.WorkflowTarget.EntityType;
            TargetEntityId = context.WorkflowTarget.EntityPublicId;
        }

        public string WorkflowExecutionPublicId { get; }
        public string StepName { get; }

        public string TargetEntityType { get; }
        public string TargetEntityId { get; }

        public string ErrorSource { get; protected set; } = string.Empty;
        public string ErrorType { get; protected set; } = string.Empty;

        public bool IsRetryable { get; protected set; }
        public bool RequiresHumanReview { get; protected set; }
    }
}
