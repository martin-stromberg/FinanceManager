using FinanceManager.Domain.WellKnown;

namespace FinanceManager.Tests.WellKnownDomain;

/// <summary>
/// Covers the URL invariant enforced by <see cref="WellKnownSettings.Update"/>: the change-password
/// redirect target must be a local root path or an absolute http/https URL — anything else would produce
/// a broken or scriptable redirect on a publicly reachable endpoint.
/// </summary>
public sealed class WellKnownSettingsTests_Initialization
{
    /// <summary>Verifies the default settings carry the documented fallback change-password URL.</summary>
    [Fact]
    public void CreateDefault_HasChangePasswordUrl()
    {
        var settings = WellKnownSettings.CreateDefault();

        Assert.Equal("/change-password", settings.ChangePasswordUrl);
        Assert.Equal(WellKnownSettings.DefaultChangePasswordUrl, settings.ChangePasswordUrl);
    }

    /// <summary>Verifies a local root path is accepted and stored.</summary>
    [Fact]
    public void Update_AcceptsLocalPath()
    {
        var settings = WellKnownSettings.CreateDefault();

        settings.Update("/account/password");

        Assert.Equal("/account/password", settings.ChangePasswordUrl);
        Assert.NotNull(settings.ModifiedUtc);
    }

    /// <summary>Verifies an absolute http/https URL is accepted and stored.</summary>
    /// <param name="url">An absolute http or https URL.</param>
    [Theory]
    [InlineData("https://idp.example.com/account/password")]
    [InlineData("http://localhost:5000/change-password")]
    public void Update_AcceptsAbsoluteHttpUrl(string url)
    {
        var settings = WellKnownSettings.CreateDefault();

        settings.Update(url);

        Assert.Equal(url, settings.ChangePasswordUrl);
    }

    /// <summary>
    /// Verifies that empty, relative, protocol-relative and non-http(s) values are rejected — a
    /// <c>javascript:</c> or <c>//host</c> value would turn the endpoint into an unsafe redirector.
    /// </summary>
    /// <param name="url">A value that violates the URL rule.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("foo")]
    [InlineData("//host/path")]
    [InlineData("ftp://host/path")]
    public void Update_RejectsInvalid(string url)
    {
        var settings = WellKnownSettings.CreateDefault();

        var act = () => settings.Update(url);

        Assert.ThrowsAny<ArgumentException>(act);
        Assert.Equal(WellKnownSettings.DefaultChangePasswordUrl, settings.ChangePasswordUrl);
    }
}
