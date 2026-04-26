using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Exceptions
{
    public sealed class CaseCreationException : WorkflowCommandException
    {
        public CaseCreationException(string message, Exception? inner = null)
            : base(message, inner) { }

        public override string FailureCode => "CASE_CREATION_FAILED";
    }
}
