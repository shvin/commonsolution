using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface ITokenPricingService
    {
        // Provide model pricing (input/output). Return USD per 1M tokens.
        (decimal inputUsdPerMillion, decimal outputUsdPerMillion) GetModelRates(string model);
        decimal ComputeCostUsd(string model, int promptTokens, int completionTokens);
    }
}
