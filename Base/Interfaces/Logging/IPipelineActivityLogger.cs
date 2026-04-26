using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Logging
{
    public interface IPipelineActivityLogger
    {
        Task LogAsync(
            string tenantId,
            string entityPublicId,
            string workflowExecutionPublicId,
            string stepName,
            string status,
            string message,
            object? data = null);
    }
}
