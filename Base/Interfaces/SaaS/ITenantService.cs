using CS.Base.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain;
using CS.Base.Domain.SaaS;
using CS.Base.Domain.UserIdentity;

namespace CS.Base.Interfaces.SaaS
{
    public interface ITenantService
    {
        Task<TableServiceResult<TenantCreationResult>> CreateFreeTenantAsync(string tid, string sub, TenantDTO tenantDto, CancellationToken cancellationToken = default);
        Task<TableServiceResult<TenantCreationResult>> CreateFreeTenantAsync(NormalizedIdentity normalizedIdentity, CancellationToken cancellationToken = default);
    }
}
