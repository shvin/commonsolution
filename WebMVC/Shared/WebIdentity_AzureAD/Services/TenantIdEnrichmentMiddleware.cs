using CS.Base.Interfaces.UserIdentity;
using CS.Services.SaaS.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using UserIdentity.Helpers;

namespace CS.WebMVC.Shared.AuthNAzureAD.Services
{
    public class TenantIdEnrichmentMiddleware
    {
        private readonly RequestDelegate _next;

        // Static list for performance
        private static readonly string[] ExcludedPaths = {
        "/Onboarding",
        "/Account"
    };

        public TenantIdEnrichmentMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context,
            IIdentityNormalizer normalizer,
            Infrastructure.AzureTableStorage.Interfaces.IEntityService<UserLookupEntity> lookupService)
        {
            var path = context.Request.Path.Value ?? "";

            // 1. Skip if not authenticated or in an excluded path
            if (!(context.User.Identity?.IsAuthenticated ?? false) ||
                ExcludedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            // 2. Short-circuit if IDs are already in the cookie
            if (context.User.HasClaim(c => c.Type == "InternalTenantId"))
            {
                await _next(context);
                return;
            }

            // 3. Normalize the external identity (Entra ID)
            var normalized = normalizer.Normalize(context.User);
            if (string.IsNullOrEmpty(normalized.ExternalUserId))
            {
                await _next(context); // Safety check: can't lookup without ID
                return;
            }

            // 4. Lookup user in DB/Table Storage
            var lookup = await lookupService.GetByKeysAsync(normalized.ExternalUserId, normalized.Provider);

            if (lookup != null)
            {
                // --- CRITICAL FIX START ---

                // A. Update the Cookie for the BROWSER (next request)
                await IdentityExtensions.RefreshInternalClaimsAsync(context, lookup.InternalTenantId, lookup.InternalUserId);

                // B. Update the USER PRINCIPAL for the CURRENT request
                // This ensures Authorization and Controllers see the IDs IMMEDIATELY.
                if (context.User.Identity is ClaimsIdentity identity)
                {
                    // Convert to string to avoid binary conversion errors
                    identity.AddClaim(new Claim("InternalTenantId", lookup.InternalTenantId.ToString()));
                    identity.AddClaim(new Claim("InternalUserId", lookup.InternalUserId.ToString()));
                }

                // --- CRITICAL FIX END ---

                await _next(context);
            }
            else
            {
                // ✅ User authenticated with Entra but not in our DB.
                // Send through PostLogin (not /Onboarding directly) so claims get written correctly.
                if (!context.Response.HasStarted)
                {
                    var encodedReturnUrl = Uri.EscapeDataString(path);
                    context.Response.Redirect($"/Onboarding/Index?returnUrl={encodedReturnUrl}");
                }
                // Do NOT call _next
            }
        }
    }
}
