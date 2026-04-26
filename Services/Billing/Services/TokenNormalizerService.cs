using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Services
{
    public sealed class TokenNormalizerService : ITokenNormalizerService
    {
        public int NormalizeToTokens(RawUsageEvent raw)
        {
            switch (raw.Feature)
            {
                case "Chat":
                case "Embedding":
                    return raw.PromptTokens + raw.CompletionTokens;

                case "Whisper":
                    // ~1500 tokens per minute of audio
                    return raw.Minutes * 1500;

                case "DocIntelPage":
                    // ~500 tokens per page processed
                    return raw.Pages * 500;

                case "PineconeQuery":
                    // baseline: 500 tokens per vector search request
                    return raw.Requests * 500;

                default:
                    throw new NotSupportedException($"Unknown feature {raw.Feature}");
            }
        }

        public decimal ComputeCostUsd(RawUsageEvent raw)
        {
            // Map to your provider's real costs for margin calc
            switch (raw.Feature)
            {
                case "Chat":
                case "Embedding":
                    // Example GPT-4o pricing (per 1M tokens)
                    decimal inRate = 2.50m / 1_000_000m;
                    decimal outRate = 10.00m / 1_000_000m;
                    return raw.PromptTokens * inRate + raw.CompletionTokens * outRate;

                case "Whisper":
                    // Whisper: $0.006/min
                    return raw.Minutes * 0.006m;

                case "DocIntelPage":
                    // Example: $1 per 1,000 pages
                    return raw.Pages * (1.0m / 1000m);

                case "PineconeQuery":
                    // Example: $0.10 per 1,000 queries
                    return raw.Requests * (0.10m / 1000m);

                default:
                    return 0;
            }
        }
    }
}
