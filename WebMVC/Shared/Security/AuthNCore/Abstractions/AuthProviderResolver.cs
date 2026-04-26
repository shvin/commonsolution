using CS.WebMVC.Shared.AuthNCore.Interfaces;
using CS.WebMVC.Shared.AuthNCore.Models;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNCore.Abstractions
{
    public class AuthProviderResolver : IAuthProviderResolver
    {
        private readonly IEnumerable<IAuthProvider> _providers;
        private readonly AuthOptions _options;

        public AuthProviderResolver(IEnumerable<IAuthProvider> providers, IOptions<AuthOptions> options)
        {
            _providers = providers;
            _options = options.Value;
        }

        public IAuthProvider GetProvider()
        {
            return _providers.First(p =>
                p.Name.Equals(_options.Provider.ToString(),
                    StringComparison.OrdinalIgnoreCase));
        }
    }
}
