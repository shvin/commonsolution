using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Llm.Models
{
    public sealed class LlmResponse
    {
        public string Content { get; set; } = default!;
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public string? ProviderRequestId { get; set; }
    }
}
