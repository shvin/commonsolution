using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public sealed class DocumentPreProcessingFailedException : WorkflowCommandException
    {
        public DocumentPreProcessingFailedException(string message, Exception? inner = null)
            : base(message, inner) { }

        public override string FailureCode => "DOCUMENT_PRE-PROCESSING_FAILED";
    }
}
