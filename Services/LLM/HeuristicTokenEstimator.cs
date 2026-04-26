using CS.Base.Domain.Billing.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Llm
{
    public sealed class HeuristicTokenEstimator : ITokenEstimator
    {
        // quick & dirty: 1 token ≈ 4 chars; add headroom for output
        public int EstimateForChat(string model, string system, string user, int maxOutputTokens)
        {
            int promptApprox = (system.Length + user.Length) / 4;
            int safety = (int)(maxOutputTokens * 0.8);
            return promptApprox + safety;
        }
    }
}
