using CS.Base.Domain.AzureDocIntel;
using CS.Base.Interfaces.AzureDocIntel;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureDocIntel.Helpers
{
    public class DocumentIntelligenceCostCalculator: IDocumentIntelligenceCostCalculator
    {
        private readonly IReadOnlyDictionary<string, DocIntelSkuPricing> _pricing;

        public DocumentIntelligenceCostCalculator(
    IOptions<DocumentIntelligencePricingSettings> options)
        {
            _pricing = new Dictionary<string, DocIntelSkuPricing>(
                options.Value.Pricing,
                StringComparer.OrdinalIgnoreCase);

            Console.WriteLine(
                $"SKUs loaded: {string.Join(", ", _pricing.Keys)}");

            Console.WriteLine(
                $"S0 Read tiers: {_pricing["S0"].Read.Count}");

            Console.WriteLine(
                $"S0 Prebuilt tiers: {_pricing["S0"].Prebuilt.Count}");
        }

        public double Calculate(DocumentIntelligenceUsageContext ctx)
        {
            if (!_pricing.TryGetValue(ctx.Sku, out var skuPricing))
            {
                // Pricing missing → do not break document processing
                return 0;
            }

            // ---- Free SKU handling ----
            if (ctx.Sku.Equals("Free", StringComparison.OrdinalIgnoreCase))
            {
                var freeRemaining =
                    Math.Max(0, skuPricing.FreePagesPerMonth - ctx.PagesUsedThisMonth);

                var billablePages =
                    Math.Max(0, ctx.PagesInRequest - freeRemaining);

                if (billablePages == 0)
                    return 0;

                return CalculateTieredCost(
                    skuPricing.Read.Values,
                    ctx.PagesUsedThisMonth,
                    billablePages);
            }

            // ---- Paid SKUs (S0 etc.) ----
            var tiers = ctx.OperationType.Equals("Read", StringComparison.OrdinalIgnoreCase)
                ? skuPricing.Read.Values
                : skuPricing.Prebuilt.Values;

            if (!tiers.Any())
                return 0;

            return CalculateTieredCost(
                tiers,
                ctx.PagesUsedThisMonth,
                ctx.PagesInRequest);
        }
        private static double CalculateTieredCost(
            IEnumerable<PagePricingTier> tiers,
            int pagesUsedBefore,
            int pagesInRequest)
        {
            var orderedTiers = tiers
                .OrderBy(t => t.UpToPages < 0 ? int.MaxValue : t.UpToPages);

            var remaining = pagesInRequest;
            var currentTotal = pagesUsedBefore;
            double cost = 0;

            foreach (var tier in orderedTiers)
            {
                if (remaining <= 0)
                    break;

                var tierLimit = tier.UpToPages < 0
                    ? int.MaxValue
                    : tier.UpToPages;

                var tierRemaining =
                    Math.Max(0, tierLimit - currentTotal);

                var pagesInTier =
                    Math.Min(remaining, tierRemaining);

                if (pagesInTier <= 0)
                    continue;

                cost +=
                    (pagesInTier / 1000.0) * tier.CostPer1000Pages;

                remaining -= pagesInTier;
                currentTotal += pagesInTier;
            }

            return cost;
        }


    }
}
