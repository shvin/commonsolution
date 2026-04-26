using CS.Base.Domain.Billing.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Llm
{
    public sealed class TokenPricingService : ITokenPricingService
    {
        private readonly Dictionary<string, (decimal input, decimal output)> _rates = new()
        {
            // Example placeholders. Update from your actual price sheet.
            ["gpt-4o"] = (input: 2.50m, output: 10.00m) // USD per 1M tokens
        };

        public (decimal inputUsdPerMillion, decimal outputUsdPerMillion) GetModelRates(string model)
            => _rates.TryGetValue(model, out var r) ? r : (3.0m, 12.0m);

        public decimal ComputeCostUsd(string model, int promptTokens, int completionTokens)
        {
            var (inRate, outRate) = GetModelRates(model);
            decimal promptCost = (promptTokens / 1_000_000m) * inRate;
            decimal completionCost = (completionTokens / 1_000_000m) * outRate;
            return decimal.Round(promptCost + completionCost, 6);
        }
    }
}
