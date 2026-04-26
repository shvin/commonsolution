using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace UserIdentity.Helpers
{
    public static class IdentityExtensions
    {
        public static async Task RefreshInternalClaimsAsync(this HttpContext context, string tenantId, string userId)
        {
            // 1. Capture the current authentication state
            var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!authResult.Succeeded || authResult.Principal == null)
            {
                return;
            }

            // 2. Clone the identity to modify it
            var identity = (ClaimsIdentity)authResult.Principal.Identity!;

            // 3. Remove existing internal claims if they exist
            RemoveClaimIfExists(identity, SecurityConstants.InternalTenantId);
            RemoveClaimIfExists(identity, SecurityConstants.InternalUserId);

            // 4. Add new internal IDs
            identity.AddClaim(new Claim(SecurityConstants.InternalTenantId, tenantId));
            identity.AddClaim(new Claim(SecurityConstants.InternalUserId, userId));

            var properties = authResult.Properties;
            properties.IsPersistent = false; // Force it to be a session cookie

            // 5. Re-sign in using the ORIGINAL properties (preserves Expiry, Persistent, etc.)
            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authResult.Properties ?? new AuthenticationProperties());
        }

        private static void RemoveClaimIfExists(ClaimsIdentity identity, string claimType)
        {
            var existingClaim = identity.FindFirst(claimType);
            if (existingClaim != null)
            {
                identity.RemoveClaim(existingClaim);
            }
        }
    }
    public static class SecurityConstants
    {
        public const string InternalTenantId = "InternalTenantId";
        public const string InternalUserId = "InternalUserId";
    }
}
