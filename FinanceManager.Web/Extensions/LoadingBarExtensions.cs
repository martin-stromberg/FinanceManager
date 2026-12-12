using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Web;

/// <summary>
/// Dependency-injection registration for the local CSP-compatible loading bar.
/// </summary>
public static class LoadingBarExtensions
{
    /// <summary>
    /// Registers the central loading-bar options and the scoped <see cref="LoadingBarService"/>.
    /// Geometry is validated eagerly at application startup because only the productive static-CSS
    /// profile (<c>3px</c> height, desktop top <c>0</c>, mobile top <c>54px</c> below
    /// <c>900px</c>, z-index <c>1200</c>) is supported. Unsupported values fail fast instead of
    /// silently losing layout or reintroducing inline styles.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional central configuration for identity, host class, palette and the supported geometry values.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddLoadingBar(this IServiceCollection services, Action<LoadingBarOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var optionsBuilder = services.AddOptions<LoadingBarOptions>();
        if (configure is not null)
        {
            optionsBuilder.Configure(configure);
        }

        optionsBuilder
            .Validate(static options => options.HasSupportedGeometry(), LoadingBarOptions.UnsupportedGeometryMessage)
            .Validate(static options => options.HasSupportedColors(), LoadingBarOptions.UnsupportedColorsMessage)
            .ValidateOnStart();

        services.AddScoped<LoadingBarService>();
        return services;
    }
}
