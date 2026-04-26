using CS.Base.Domain.Llm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.LLM
{
    public static class AIExecutionContextDebugExtensions
    {
        public static IDictionary<string, string?> Dump(
            this AIExecutionContext? ctx)
        {
            if (ctx == null)
                return new Dictionary<string, string?>
                {
                    ["Context"] = "NULL"
                };

            return new Dictionary<string, string?>
            {
                ["TenantId"] = ctx.TenantId,
                ["EntityPublicId"] = ctx.EntityPublicId,
                ["ExecutionId"] = ctx.ExecutionId,
                ["CommandName"] = ctx.CommandName,
                ["CorrelationId"] = ctx.CorrelationId
            };
        }
    }
}
