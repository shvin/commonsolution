using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public abstract class WorkflowCommandException : Exception
    {
        protected WorkflowCommandException(string message, Exception? inner = null)
            : base(message, inner) { }

        public abstract string FailureCode { get; }
        public virtual bool IsRetryable => false;
    }
}
