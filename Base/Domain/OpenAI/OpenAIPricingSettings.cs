using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{   public class OpenAIPricingSettings
    {
        public Dictionary<string, OpenAIModelPricing> Pricing { get; set; } = new();
    }
    public class OpenAIModelPricing
    {
        public double InputPer1M { get; set; }
        public double CachedInputPer1M { get; set; }
        public double OutputPer1M { get; set; }
    }
}
