using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace UserIdentity.Helpers
{
    using CS.Base.Domain.UserIdentity;
    using CS.Base.Interfaces.UserIdentity;
    using DocumentFormat.OpenXml.Spreadsheet;
    using Microsoft.Graph.Models;
    using System.Security.Claims;

    /* Ref: https://chatgpt.com/c/69a91c82-5424-8323-84ba-159f16570cb6
     * A single normalized identity object is the design to support multiple IdPs like 
     * Auth0, Azure AD / Entra External ID, Google, Okta, etc..
     * 1: reads ClaimsPrincipal
     * 2: maps provider-specific claims → normalized identity 
     * 3: used by controllers / onboarding / tenant resolution 
     *  
     *  IDP (Auth0 / Azure AD / Google / etc)
     *  ↓
     *  ClaimsPrincipal
     *  ↓
     *  Identity Normalizer
     *  ↓
     *  NormalizedIdentity
     *  ↓
     *  Application logic (onboarding, tenant resolution, etc.)
     *  
     *  This way the rest of your application never depends on IdP-specific claim names.
     *  Normalized Identity Object: Represents the canonical user identity inside the app.
     *  Example output:
     *  {
     *  "provider": "AzureAD",
     *  "externalUserId": "a8c74241-d8fd-4774-b791-45139320a561",
     *  "email": "support@shvin.in",
     *  "name": "Support User",
     *  "tenantId": "b2219a39-814d-4c01-85ea-25a4d0f0b7b2"
     *  }
     *  Why This Pattern Is Powerful: Entire application becomes IdP-agnostic.
     *  | Layer               | Responsibility           |
        | ------------------- | ------------------------ |
        | IdP                 | Authenticates user       |
        | Identity Normalizer | Maps claims              |
        | App                 | Uses normalized identity |
        | Onboarding          | Creates tenant/user      |
     * Controllers never deal with claims like:
     *  preferred_username
        objectidentifier
        org_id
        emails
     * They only see:
     *  identity.Email
        identity.ExternalUserId
        identity.TenantId
     * 
     */

    public class IdentityNormalizer : IIdentityNormalizer
    {
        public NormalizedIdentity Normalize(ClaimsPrincipal user)
        {
            // map claims depending on the provider.

            if (IsEntra(user))
                return MapEntra(user);

            return MapEntra(user);

            /*if (IsAuth0(user))
                return MapAuth0(user);

            return MapGeneric(user);*/
        }

        private bool IsEntra(ClaimsPrincipal user)
        {
            return user.HasClaim(c =>
                c.Type == "http://schemas.microsoft.com/identity/claims/objectidentifier"
                || c.Type == "http://schemas.microsoft.com/identity/claims/tenantid");
        }

        private bool IsAuth0(ClaimsPrincipal user)
        {
            return user.HasClaim(c => c.Type == "sub")
                && user.HasClaim(c => c.Type == "email");
        }

        private NormalizedIdentity MapEntra(ClaimsPrincipal user)
        {
            return new NormalizedIdentity
            {
                Provider = "EntraCIAM",

                ExternalUserId =
                    user.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
                    ?? user.FindFirst("sub")?.Value
                    ?? user.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value,

                Email = user.FindFirst("preferred_username")?.Value ?? user.FindFirst("useremail")?.Value,

                Name = user.FindFirst("name")?.Value ?? user.FindFirst("preferred_username")?.Value,

                TenantId =
                    user.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value,

                InternalTenantId = user.FindFirst("InternalTenantId")?.Value,
                InternalUserId = user.FindFirst("InternalUserId")?.Value,

                Principal = user
            };
        }

        /*private NormalizedIdentity MapAuth0(ClaimsPrincipal user)
        {
            return new NormalizedIdentity
            {
                Provider = "Auth0",

                ExternalUserId = user.FindFirstValue("sub"),

                Email =
                    user.FindFirstValue(ClaimTypes.Email)
                    ?? user.FindFirstValue("email"),

                Name =
                    user.FindFirstValue(ClaimTypes.Name)
                    ?? user.FindFirstValue("name"),

                TenantId =
                    user.FindFirstValue("org_id"),

                Principal = user
            };
        }*/

        /*private NormalizedIdentity MapGeneric(ClaimsPrincipal user)
        {
            return new NormalizedIdentity
            {
                Provider = "Generic",

                ExternalUserId =
                    user.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? user.FindFirstValue("sub"),

                Email =
                    user.FindFirstValue(ClaimTypes.Email),

                Name =
                    user.FindFirstValue(ClaimTypes.Name),

                Principal = user
            };
        }*/
    }
}
