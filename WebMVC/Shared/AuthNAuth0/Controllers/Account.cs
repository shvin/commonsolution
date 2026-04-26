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

namespace CS.WebMVC.Shared.AuthNAuth0.Controllers
{
    public class AccountController : Controller
    {
        // 🔹 Trigger Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = "/")
        {
            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = returnUrl
                },
                "Auth0"); // ✅ Use Auth0 scheme
        }

        // 🔹 Logout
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
    }
}
