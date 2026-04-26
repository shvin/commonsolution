using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Models
{
    public class RawUsageEvent
    {
        public string TenantId { get; set; } = default!;
        public string Feature { get; set; } = default!;   // "Chat", "Embedding", "PineconeQuery", "DocIntelPage", "Whisper"
        public int PromptTokens { get; set; }             // for LLMs
        public int CompletionTokens { get; set; }         // for LLMs
        public int Pages { get; set; }                    // for Doc Intel
        public int Minutes { get; set; }                  // for Whisper
        public int Requests { get; set; }                 // for Pinecone
        public string Model { get; set; } = default!;     // e.g. "gpt-4o", "whisper-1"
        public string? Metadata { get; set; }
    }
}
