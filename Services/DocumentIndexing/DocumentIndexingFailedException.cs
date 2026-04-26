using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentIndexing
{
    public sealed class DocumentIndexingFailedException : WorkflowCommandException
    {
        public DocumentIndexingFailedException(string message, Exception? inner = null)
            : base(message, inner) { }

        public override string FailureCode => "DOCUMENT_INDEXING_FAILED";
    }
}
