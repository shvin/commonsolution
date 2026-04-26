using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace CS.WebMVC.Shared.AppSidebar;

/// <summary>
/// Development / demo middleware that reads a <c>webshell-demo-role</c> cookie
/// and constructs a <see cref="ClaimsPrincipal"/> so WebShell RBAC nav filtering
/// works without connecting to a real IDP.
///
/// Also mounts a POST <c>/_webshell/switch-role</c> handler used by the
/// sidebar role-switcher widget.
///
/// <para><strong>Do not use in production.</strong></para>
/// </summary>
internal sealed class SimulatedAuthMiddleware
{
    private const string CookieName   = "webshell-demo-role";
    private const string SwitchPath   = "/_webshell/switch-role";
    private const string AuthScheme   = "WebShellSimulated";

    private readonly RequestDelegate _next;

    public SimulatedAuthMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        // ── Role-switch endpoint ────────────────────────────────────────────
        if (context.Request.Method == HttpMethods.Post &&
            context.Request.Path  == SwitchPath)
        {
            var role = context.Request.Form["role"].ToString();
            if (!string.IsNullOrWhiteSpace(role))
            {
                context.Response.Cookies.Append(CookieName, role,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        SameSite = SameSiteMode.Lax,
                        // Session cookie — clears when browser closes
                    });
            }

            // Redirect back to the page that submitted the form
            var referer = context.Request.Headers.Referer.ToString();
            context.Response.Redirect(string.IsNullOrEmpty(referer) ? "/" : referer);
            return;
        }

        // ── Populate HttpContext.User from cookie ───────────────────────────
        var cookieRole = context.Request.Cookies[CookieName];
        if (!string.IsNullOrWhiteSpace(cookieRole))
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name,  $"{cookieRole} (simulated)"),
                new Claim(ClaimTypes.Role,   cookieRole),
            };
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(claims, AuthScheme));
        }

        await _next(context);
    }
}
