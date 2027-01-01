namespace FinanceManager.Web.Services;

/// <summary>
/// Configuration of the foreign-exchange provider binding (section <c>"Fx"</c>).
/// </summary>
public sealed class FxOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Fx";

    /// <summary>Default Frankfurter API server root (ECB reference rates, no API key).</summary>
    public const string DefaultBaseUrl = "https://api.frankfurter.dev";

    /// <summary>
    /// Base URL of the FX API server root. Defaults to <see cref="DefaultBaseUrl"/>.
    /// The provider owns the API version path segment (<c>/v1</c>) itself; a trailing
    /// <c>/v1</c> configured here is tolerated and stripped during normalization, so
    /// configurations carried over from the versionless era keep working unchanged.
    /// </summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>HTTP timeout in seconds applied to the named "Frankfurter" client.</summary>
    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>Master switch: <c>false</c> disables all provider calls (service falls back to stored rates or null).</summary>
    public bool Enabled { get; set; } = true;
}
