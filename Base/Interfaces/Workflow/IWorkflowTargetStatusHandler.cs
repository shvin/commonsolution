using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Workflow
{
    public interface IWorkflowTargetStatusHandler
    {
        /// <summary>For logging & diagnostics</summary>
        string Name { get; }

        /// <summary>Which entity type this handler supports</summary>
        string TargetEntityType { get; }   // e.g. "LegalCase", "Claim"

        Task MarkQueuedAsync(string tenantId, string targetEntityId);
        Task MarkProcessorErrorAsync(string tenantId, string targetEntityId, string error);
        Task MarkWorkflowStartedAsync(string tenantId, string targetEntityId);
        Task MarkWorkflowCompletedAsync(string tenantId, string targetEntityId);
    }
}
