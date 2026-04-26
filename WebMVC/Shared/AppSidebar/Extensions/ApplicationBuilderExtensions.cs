using Microsoft.AspNetCore.Builder;

namespace CS.WebMVC.Shared.AppSidebar.Extensions;

/// <summary>
/// <see cref="IApplicationBuilder"/> extension methods for the WebShell RCL.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Registers the WebShell simulated-auth middleware.
    ///
    /// The middleware reads a <c>webshell-demo-role</c> session cookie and
    /// populates <c>HttpContext.User</c> with that role so the sidebar's RBAC
    /// nav-item filtering works without connecting to a real IDP.
    ///
    /// It also mounts a <c>POST /_webshell/switch-role</c> endpoint consumed
    /// by the sidebar role-switcher widget.
    ///
    /// <para>
    /// <strong>Call this before <c>UseAuthorization()</c></strong> so the
    /// simulated principal is in place when the auth middleware evaluates it.
    /// </para>
    ///
    /// <para><strong>Do not use in production.</strong></para>
    /// </summary>
    public static IApplicationBuilder UseWebShellSimulatedAuth(
        this IApplicationBuilder app) =>
        app.UseMiddleware<SimulatedAuthMiddleware>();
}
