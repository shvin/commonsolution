using CS.Base.Domain.OpenAI;
using CS.Base.Interfaces.OpenAI;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Helpers
{
    public class OpenAICostCalculator : IOpenAICostCalculator
    {
        private readonly IReadOnlyDictionary<string, OpenAIModelPricing> _pricing;

        public OpenAICostCalculator(
            IOptions<Dictionary<string, OpenAIModelPricing>> pricing)
        {
            _pricing = pricing.Value;
        }

        public OpenAICostBreakdown Calculate(
    string model,
    OpenAIUsage usage)
        {
            if (!_pricing.TryGetValue(model, out var modelPricing))
            {
                // ⚠️ Pricing missing should never break production flows
                // Validation already ran at startup
                return OpenAICostBreakdown.Zero;
            }

            var cachedTokens = usage.CachedPromptTokens;
            var billablePromptTokens =
                Math.Max(0, usage.PromptTokens - cachedTokens);

            return new OpenAICostBreakdown
            {
                PromptCostUsd =
                    billablePromptTokens * modelPricing.InputPer1M / 1_000_000d,

                CachedPromptCostUsd =
                    cachedTokens * modelPricing.CachedInputPer1M / 1_000_000d,

                CompletionCostUsd =
                    usage.CompletionTokens * modelPricing.OutputPer1M / 1_000_000d
            };
        }
    }
}
