using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.SaaS
{
    public interface ITenantUserService
    {
        Task<string?> GetSaaSTenantIdForUserAsync(string userId);
    }
}
