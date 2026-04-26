using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface ITokenEstimator
    {
        // Best-effort estimate BEFORE the call (prompt + system + tools + max completion allowance)
        int EstimateForChat(string model, string system, string user, int maxOutputTokens);
    }
}
