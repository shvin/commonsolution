using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIUsageContext
    {
        public string Model { get; init; } = default!;
        public string Endpoint { get; init; } = default!;
        public string RequestBody { get; init; } = default!;
        public string ResponseBody { get; init; } = default!;

        // Optional but powerful
        public string? TenantId { get; init; }
        public string? EntityPublicId { get; init; }
        public string? ExecutionId { get; init; }
        public string? CommandName { get; init; }
        public string? CorrelationId { get; init; }
    }
}
