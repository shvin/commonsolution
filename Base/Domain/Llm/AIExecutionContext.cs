using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Llm
{
    public sealed class AIExecutionContext
    {
        public string? TenantId { get; init; }
        public string? EntityPublicId { get; init; }
        public string? ExecutionId { get; init; }
        public string? CommandName { get; init; }
        public string? CorrelationId { get; init; }
    }
}
