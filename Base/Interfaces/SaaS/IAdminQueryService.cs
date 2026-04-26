using CS.Base.Domain.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.SaaS
{
    public interface IAdminQueryService
    {
        Task<IEnumerable<TenantUserWithTenantView>> GetUsersWithTenantAsync();
    }
}
