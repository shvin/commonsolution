using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.AzureDocIntel
{
    public sealed class DocumentIntelligencePricingSettings
    {
        public Dictionary<string, DocIntelSkuPricing> Pricing { get; set; } = new();
    }

    public sealed class DocIntelSkuPricing
    {
        public int FreePagesPerMonth { get; set; }

        public Dictionary<string, PagePricingTier> Read { get; set; }
            = new();

        public Dictionary<string, PagePricingTier> Prebuilt { get; set; }
            = new();
    }

    public sealed class PagePricingTier
    {
        public int UpToPages { get; set; }
        public double CostPer1000Pages { get; set; }
    }

}
