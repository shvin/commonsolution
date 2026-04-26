using CS.WebMVC.Shared.AuthNCore.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNCore.Abstractions
{
    public interface IAuthProviderResolver
    {
        IAuthProvider GetProvider();
    }
}
