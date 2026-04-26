using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CS.Base.Domain.Case;

namespace CS.Base.Interfaces.SaaS
{
    public interface IFeatureUsageService
    {
        Task CreateUsageLogAsync(string saaSTenantId, string featureCode, string userId, CancellationToken cancellationToken = default);
        Task<int> GetUsageCountAsync(string saaSTenantId, string featureCode, string userId, CancellationToken cancellationToken = default);
    }
}
