using CS.Base.Interfaces.SaaS;
using CS.Base.Interfaces.UserIdentity;
using CS.WebMVC.Shared.WebFoundation.Controllers;
using CS.Services.SaaS.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Onboarding.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using UserIdentity.Helpers;
using CS.Base.Domain.UserIdentity;

namespace CS.WebMVC.Shared.Onboarding.Controllers
{
    [Authorize]
    public class OnboardingController : AppControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IUserOnboardingService _userOnboardingService;
        private readonly IIdentityNormalizer _identityNormalizer;
        private readonly ILogger<OnboardingController> _logger;

        public OnboardingController(IConfiguration config, ILogger<OnboardingController> logger, IUserOnboardingService userOnboardingService, IIdentityNormalizer identityNormalizer)
            : base(identityNormalizer)
        {
            _config = config;
            _logger = logger;
            _userOnboardingService = userOnboardingService;
            _identityNormalizer = identityNormalizer;
        }
        
        [HttpGet]
        public async Task<IActionResult> IndexAsync(string returnUrl = "/")
        {
            if (!Url.IsLocalUrl(returnUrl)) returnUrl = "/";

            var identity = _identityNormalizer.Normalize(User);

            try
            {
                var result = await _userOnboardingService.EnsureUserOnboardedAsync(identity);

                if (result == null)
                {
                    _logger.LogWarning("Onboarding returned null for {ExternalId}", identity.ExternalUserId);
                    return RedirectToAction("Welcome", new { status = "error", returnUrl });
                }

                // ✅ Cookie write inside a full server-side GET — no XHR in sight
                await HttpContext.RefreshInternalClaimsAsync(result.TenantId, result.UserId);

                var status = result.IsNew ? "new" : "back";
                return RedirectToAction("Welcome", new { status, returnUrl });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Onboarding failed for {ExternalId}", identity.ExternalUserId);
                return RedirectToAction("Welcome", new { status = "error", returnUrl });
            }
        }

        // ✅ Pure display — no DB, no cookie writes, just shows the right state
        [HttpGet]
        public IActionResult Welcome(string status = "back", string returnUrl = "/")
        {
            if (!Url.IsLocalUrl(returnUrl)) returnUrl = "/";

            // Guard: if Index somehow didn't write the claim, loop back
            if (status != "error" && !User.HasClaim(c => c.Type == "InternalTenantId"))
            {
                _logger.LogWarning("Welcome reached without InternalTenantId claim, re-running Index");
                return RedirectToAction("Index", new { returnUrl });
            }

            return View(new OnboardingWelcomeViewModel
            {
                Status = status,
                Name = User.Identity?.Name ?? "there",
                ReturnUrl = returnUrl
            });
        }

        /*[HttpPost]
        public async Task<IActionResult> Process()
        {
            var result = await _userOnboardingService.EnsureUserOnboardedAsync(CurrentIdentity);

            if (result == null) return BadRequest();

            // Update the cookie with InternalTenantId and InternalUserId
            await HttpContext.RefreshInternalClaimsAsync(result.TenantId, result.UserId);

            return Json(new
            {
                status = result.IsNew ? "Created" : "AlreadyExists",
                name = CurrentIdentity.Name
            });
        }*/

        /*private async Task RefreshSignInWithInternalClaims(string tenantId, string userId)
        {
            // 1. Get the current authentication result (this includes existing properties)
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Principal == null) return;

            // 2. Get the identity from the current principal
            var identity = (ClaimsIdentity)User.Identity!;

            // Clean up old ones if they exist (prevents the cookie from growing 
            // every time the user refreshes the onboarding page)
            var existingTid = identity.FindFirst("InternalTenantId");
            if (existingTid != null) identity.RemoveClaim(existingTid);

            var existingUid = identity.FindFirst("InternalUserId");
            if (existingUid != null) identity.RemoveClaim(existingUid);

            // Add new internal IDs
            identity.AddClaim(new Claim("InternalTenantId", tenantId));
            identity.AddClaim(new Claim("InternalUserId", userId));

            // 4. Reuse the EXISTING properties instead of creating new ones
            // This preserves the IsPersistent, ExpiresUtc, and IssuedUtc values
            // that were set during the initial login or by Program.cs
            var properties = result.Properties;
            properties.IsPersistent = false; // Force it to be a session cookie

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                properties); // Use the captured properties
        }*/
    }
}
