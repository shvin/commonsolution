using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Models
{
    public sealed class TenantBalanceDto
    {
        public long TokenBalance { get; set; }                      // current wallet tokens
        public long MonthTokensUsed { get; set; }                   // for analytics
        public DateTimeOffset LastUpdatedUtc { get; set; }
        public string? PlanCode { get; set; }                       // "FREE", "STARTER", etc.
        public bool OverageEnabled { get; set; } = false;           // allow going negative (bill later)?
        public long SoftWarnThresholdTokens { get; set; }           // e.g., 80% of plan tokens
        public long HardStopThresholdTokens { get; set; }           // e.g., 100% of plan tokens

        public static implicit operator TenantBalanceDto(TableServiceResult<TenantBalanceDto> v)
        {
            throw new NotImplementedException();
        }
    }
}
