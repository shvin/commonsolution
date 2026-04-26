using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Llm.Models
{
    public sealed class LlmRequest
    {
        public string TenantId { get; set; } = default!;
        public string Feature { get; set; } = "RAG";
        public string Model { get; set; } = "gpt-4o";
        public string SystemPrompt { get; set; } = default!;
        public string UserPrompt { get; set; } = default!;
        public int MaxOutputTokens { get; set; } = 512;
        public object? ProviderSpecific { get; set; }
    }
}
