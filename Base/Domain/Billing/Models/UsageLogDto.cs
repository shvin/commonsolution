using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Models
{
    public sealed class UsageLogDto
    {
        public string Feature { get; set; } = default!;             // "Transcription","RAG","QA"
        public string Model { get; set; } = default!;               // "gpt-4o", "text-embedding-3-large"
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens => PromptTokens + CompletionTokens;
        public decimal UnitCostUsd { get; set; }                    // $ per 1M tokens (input/output split if you wish)
        public decimal AmountUsd { get; set; }                      // computed cost for this call
        public string? RequestId { get; set; }                      // provider request id for audit
        public DateTimeOffset CreatedUtc { get; set; }
        public string? MetadataJson { get; set; }                   // payload size, claim id, etc.
    }
}
