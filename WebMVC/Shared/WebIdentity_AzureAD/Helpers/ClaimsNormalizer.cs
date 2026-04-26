using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNAzureAD.Helpers
{
    public static class ClaimsNormalizer
    {
        public static void Normalize(ClaimsIdentity identity)
        {
            if (identity == null) return;

            var name = identity.FindFirst("name")?.Value;
            var given = identity.FindFirst(ClaimTypes.GivenName)?.Value
                        ?? identity.FindFirst("givenname")?.Value;

            var surname = identity.FindFirst(ClaimTypes.Surname)?.Value
                          ?? identity.FindFirst("surname")?.Value;

            var email =
                identity.FindFirst("preferred_username")?.Value ??
                identity.FindFirst(ClaimTypes.Email)?.Value ??
                identity.FindFirst("useremail")?.Value ??
                identity.FindFirst("usermail")?.Value;

            string displayName = name;

            if (string.IsNullOrWhiteSpace(displayName) || displayName == "unknown")
            {
                displayName = $"{given} {surname}".Trim();
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = email;
            }

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                var existing = identity.FindFirst("name");
                if (existing != null)
                    identity.RemoveClaim(existing);

                identity.AddClaim(new Claim("name", displayName));
            }

            // Normalize Email
            if (!identity.HasClaim(c => c.Type == ClaimTypes.Email) && !string.IsNullOrWhiteSpace(email))
            {
                identity.AddClaim(new Claim(ClaimTypes.Email, email));
            }
        }
    }
}
