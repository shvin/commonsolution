using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class DocumentPreProcessingRequest
    {
        public string SaaSTenantId { get; init; }
        public string DocumentPublicId { get; init; }

        public byte[] FileBytes { get; init; }

        public string FileName { get; init; }
        public string BlobPath { get; init; }

        public int BatchSize { get; init; }

        public WorkflowContext Context { get; init; }
    }
}
