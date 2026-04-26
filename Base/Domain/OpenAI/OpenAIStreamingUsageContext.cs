using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIStreamingUsageContext
    {
        public string TenantId { get; init; } = default!;
        public string EntityPublicId { get; init; } = default!;
        public string ExecutionId { get; init; } = default!;
        public string CommandName { get; init; } = default!;
        public string CorrelationId { get; init; } = default!;
        public string Model { get; init; } = default!;
        public string RequestBody { get; init; } = default!;
        public string ResponseBody { get; init; } = default!;
        public int PromptTokens { get; init; }
        public int CompletionTokens { get; init; }
        public int CachedPromptTokens { get; init; } = 0;
    }
}
