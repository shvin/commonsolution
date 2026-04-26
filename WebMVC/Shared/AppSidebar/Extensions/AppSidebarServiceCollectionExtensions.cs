using CS.WebMVC.Shared.AppSidebar.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CS.WebMVC.Shared.AppSidebar.Extensions;

/// <summary>
/// DI registration helpers for the WebShell navigation component.
/// </summary>
public static class AppSidebarServiceCollectionExtensions
{
    /// <summary>
    /// Registers the WebShell sidebar configuration with the DI container.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Delegate to configure <see cref="WebShellOptions"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddAppSidebar(
        this IServiceCollection services,
        Action<WebShellOptions> configure)
    {
        services.Configure(configure);
        return services;
    }
}
