using CS.WebMVC.Shared.AuthNCore.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNCore.Models
{
    public class AuthOptions
    {
        /// <summary>
        /// Which identity provider should be used.
        /// </summary>
        public AuthProviderType Provider { get; set; } = AuthProviderType.Auth0;

        /// <summary>
        /// Enable authentication middleware.
        /// </summary>
        public bool EnableAuthentication { get; set; } = true;

        /// <summary>
        /// Enable authorization policies.
        /// </summary>
        public bool EnableAuthorization { get; set; } = true;

        /// <summary>
        /// Default login redirect path.
        /// </summary>
        public string LoginPath { get; set; } = "/account/login";

        /// <summary>
        /// Default logout redirect path.
        /// </summary>
        public string LogoutPath { get; set; } = "/account/logout";

        /// <summary>
        /// Callback path for external providers.
        /// </summary>
        public string CallbackPath { get; set; } = "/auth/callback";

        /// <summary>
        /// Whether cookie-based auth should be enabled.
        /// Useful for MVC apps.
        /// </summary>
        public bool UseCookies { get; set; } = true;

        /// <summary>
        /// Token lifetime in minutes (for APIs).
        /// </summary>
        public int TokenLifetimeMinutes { get; set; } = 60;

        /// <summary>
        /// Allow automatic challenge when unauthorized.
        /// </summary>
        public bool AutoChallenge { get; set; } = true;
    }
}
