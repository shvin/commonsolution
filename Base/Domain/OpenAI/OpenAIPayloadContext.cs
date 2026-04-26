using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIPayloadContext
    {
        public string TenantId { get; init; } = "system";
        public string RequestId { get; init; } = default!;
        public string RequestJson { get; init; } = default!;
        public string ResponseJson { get; init; } = default!;
        public DateTime UtcNow { get; init; }
    }
}
