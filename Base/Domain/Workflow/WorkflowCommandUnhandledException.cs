using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowCommandUnhandledException : WorkflowCommandException
    {
        public string CommandName { get; }

        public WorkflowCommandUnhandledException(string commandName, Exception inner)
        : base(inner.Message, inner) // 🔥 preserve message
        {
            CommandName = commandName;
        }

        public override string FailureCode => "UNHANDLED_COMMAND_EXCEPTION";
        public override bool IsRetryable => true;
    }
}
