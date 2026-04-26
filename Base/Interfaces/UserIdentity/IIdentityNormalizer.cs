using CS.Base.Domain.UserIdentity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.UserIdentity
{
    public interface IIdentityNormalizer
    {
        NormalizedIdentity Normalize(ClaimsPrincipal user);
    }
}
