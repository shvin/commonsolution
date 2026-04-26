using CS.Base.Domain.Billing.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Billing.Interfaces
{
    public interface IUsageLogger
    {
        Task LogAsync(string saaSTenantId, RawUsageEvent usage, CancellationToken ct);
    }
}
