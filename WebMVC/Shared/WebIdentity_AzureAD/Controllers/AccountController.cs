using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using CS.Base.Interfaces.UserIdentity;
using CS.Base.Interfaces.SaaS;
using CS.Base.Domain.SaaS;
using System.Security.Claims;

namespace CS.WebMVC.Shared.AuthNAzureAD.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<AccountController> _logger;
        private readonly IIdentityNormalizer _identityNormalizer;
        private readonly IUserOnboardingStrategyResolver _strategyResolver;
        private readonly IUserOnboardingService _userOnboardingService;
        public AccountController(IConfiguration config, ILogger<AccountController> logger, IIdentityNormalizer identityNormalizer, IUserOnboardingService userOnboardingService)
        {
            _config = config;
            _logger = logger;
            _identityNormalizer = identityNormalizer;
            _userOnboardingService = userOnboardingService;
        }

        /* [1] Invoked when user clicks Sign-in in the UI */
        [HttpGet]
        public IActionResult Login(string returnUrl = "/Account/PostLogin")
        {
            returnUrl ??= _config["DefaultReturnUrl"] ?? "/";

            if (!Url.IsLocalUrl(returnUrl))
                returnUrl = "/";

            return Challenge(
                new AuthenticationProperties 
                {
                    RedirectUri = returnUrl
                },
                OpenIdConnectDefaults.AuthenticationScheme);
        }

        /* [2] Auto-Invoked by Idp, AFTER AuthN, because we have configured this as returnUrl in [1] */
        [Authorize]
        public async Task<IActionResult> PostLogin()
        {
            // Defensive guard
            if (!User.Identity?.IsAuthenticated ?? true) return RedirectToAction("Login");

            // Normalize Entra Identity
            var identity = _identityNormalizer.Normalize(User);

            string returnUrl = _config["DefaultReturnUrl"] ?? "/";

            // Already fully onboarded — skip straight through
            if (User.HasClaim(c => c.Type == "InternalTenantId"))
                return Redirect(returnUrl);

            // Commenting to make this a Lean router — no DB calls, no cookie writes
            //OnboardingResult? onboardingResult = await _userOnboardingService.IsUserOnboardedAsync(identity);

            /*if (onboardingResult is not null)
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Onboarding");*/

            // Needs onboarding (new user) or claim refresh (returning user, stale cookie)
            return RedirectToAction("Index", "Onboarding", new { returnUrl });
        }

        [HttpGet]
        public IActionResult Logout()
        {
            return SignOut(
                new AuthenticationProperties
                {
                    RedirectUri = "/"
                },
                CookieAuthenticationDefaults.AuthenticationScheme,
                OpenIdConnectDefaults.AuthenticationScheme);
        }

        // 🔹 Inspect Auth0 Response (Claims + Tokens)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var result = await HttpContext.AuthenticateAsync();

            var claims = User.Claims
                .Select(c => new
                {
                    c.Type,
                    c.Value
                })
                .ToList();

            var accessToken = await HttpContext.GetTokenAsync("access_token");
            var idToken = await HttpContext.GetTokenAsync("id_token");

            return Json(new
            {
                IsAuthenticated = User.Identity?.IsAuthenticated,
                AuthenticationType = User.Identity?.AuthenticationType,
                Name = User.Identity?.Name,
                Claims = claims,
                AccessToken = accessToken,
                IdToken = idToken
            });
        }
        [Authorize]
        [HttpGet("/Account/whoami/{code}")]
        public async Task<IActionResult> WhoAmI(string code)
        {
            // 1. Basic Security: Only show details if a secret code matches (from AppSettings)
            // You could also check if User.IsInRole("Admin")
            var secretDebugCode = "MySuperSecret123"; // Move this to your configuration!
            bool isAuthorizedDebug = (code == secretDebugCode);

            // 2. Get the RAW Authentication Ticket details
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Principal == null)
            {
                return Unauthorized(new { Message = "Not logged in or cookie invalid" });
            }

            // 3. Extract Metadata from the Authentication Properties
            var props = result.Properties;

            var debugInfo = new
            {
                // --- Identity Info ---
                User = new
                {
                    Name = User.Identity?.Name,
                    IsAuthenticated = User.Identity?.IsAuthenticated,
                    AuthenticationType = User.Identity?.AuthenticationType
                },

                // --- THE "DNA" OF THE COOKIE (Troubleshooting section) ---
                CookieMetadata = new
                {
                    IsPersistent = props.IsPersistent,
                    IssuedUtc = props.IssuedUtc,
                    ExpiresUtc = props.ExpiresUtc,
                    AllowRefresh = props.AllowRefresh,
                    RedirectUri = props.RedirectUri,
                    // Calculate remaining time
                    TimeRemaining = props.ExpiresUtc.HasValue
                        ? (props.ExpiresUtc.Value - DateTimeOffset.UtcNow).ToString()
                        : "N/A (Session Cookie)"
                },

                // --- Internal Claims (only if authorized with code) ---
                InternalClaims = new
                {
                    TenantId = User.FindFirstValue("InternalTenantId"),
                    UserId = User.FindFirstValue("InternalUserId")
                },

                // --- FULL CLAIMS DUMP (Redacted if no code provided) ---
                Claims = isAuthorizedDebug
                    ? User.Claims.Select(c => new { c.Type, c.Value }).ToList()
                    : (object)"Restricted. Provide valid 'code' in URL to see all claims."
            };

            return Json(debugInfo);
        }
    }
}
