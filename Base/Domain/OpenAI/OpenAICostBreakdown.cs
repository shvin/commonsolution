using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAICostBreakdown
    {
        public double PromptCostUsd { get; init; }
        public double CachedPromptCostUsd { get; init; }
        public double CompletionCostUsd { get; init; }

        public double TotalCostUsd => PromptCostUsd + CachedPromptCostUsd + CompletionCostUsd;

        public static OpenAICostBreakdown Zero => new()
        {
            PromptCostUsd = 0,
            CachedPromptCostUsd = 0,
            CompletionCostUsd = 0
        };
    }
}
