using FinanceManager.Web.Infrastructure;
using FinanceManager.Web.Services.Help;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Unit coverage for <see cref="SupportedAcceptLanguageResolver"/>.
/// </summary>
public sealed class SupportedAcceptLanguageResolverTests
{
    /// <summary>Higher-quality supported languages win over lower-quality supported languages.</summary>
    [Fact]
    public void Resolve_UsesQualityWeighting()
    {
        var result = SupportedAcceptLanguageResolver.Resolve("en;q=0.7,de;q=0.8");

        Assert.Equal("de", result);
    }

    /// <summary>Languages with equal quality keep their original header order.</summary>
    /// <param name="acceptLanguage">The Accept-Language header value.</param>
    /// <param name="expected">The expected resolved language.</param>
    [Theory]
    [InlineData("en;q=0.8,de;q=0.8", "en")]
    [InlineData("de;q=0.8,en;q=0.8", "de")]
    public void Resolve_PreservesHeaderOrder_ForEqualQuality(string acceptLanguage, string expected)
    {
        var result = SupportedAcceptLanguageResolver.Resolve(acceptLanguage);

        Assert.Equal(expected, result);
    }

    /// <summary>Regional variants fall back to their supported parent language.</summary>
    /// <param name="acceptLanguage">The Accept-Language header value.</param>
    /// <param name="expected">The expected resolved language.</param>
    [Theory]
    [InlineData("de-DE", "de")]
    [InlineData("de-DE-x-private", "de")]
    [InlineData("en-US", "en")]
    [InlineData("DE-de", "de")]
    public void Resolve_UsesRegionalParentFallback(string acceptLanguage, string expected)
    {
        var result = SupportedAcceptLanguageResolver.Resolve(acceptLanguage);

        Assert.Equal(expected, result);
    }

    /// <summary>Unsupported languages are skipped in favor of the next supported language.</summary>
    [Fact]
    public void Resolve_SkipsUnsupportedLanguages()
    {
        var result = SupportedAcceptLanguageResolver.Resolve("fr;q=1,en;q=0.5");

        Assert.Equal("en", result);
    }

    /// <summary>Wildcards do not count as explicit language preferences.</summary>
    /// <param name="acceptLanguage">The Accept-Language header value.</param>
    /// <param name="expected">The expected resolved language.</param>
    [Theory]
    [InlineData("*", "de")]
    [InlineData("*,en;q=0.5", "en")]
    public void Resolve_IgnoresWildcards(string acceptLanguage, string expected)
    {
        var result = SupportedAcceptLanguageResolver.Resolve(acceptLanguage);

        Assert.Equal(expected, result);
    }

    /// <summary>Entries with unusable quality values are ignored.</summary>
    /// <param name="acceptLanguage">The Accept-Language header value.</param>
    [Theory]
    [InlineData("de;q=0,en;q=0.5")]
    [InlineData("de;q=abc,en;q=0.5")]
    [InlineData("de;q=1.5,en;q=0.5")]
    public void Resolve_IgnoresInvalidQualityEntries(string acceptLanguage)
    {
        var result = SupportedAcceptLanguageResolver.Resolve(acceptLanguage);

        Assert.Equal("en", result);
    }

    /// <summary>Missing or empty headers use the configured default language.</summary>
    /// <param name="acceptLanguage">The Accept-Language header value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(",,,")]
    public void Resolve_UsesDefaultLanguage_WhenNoSupportedLanguageExists(string? acceptLanguage)
    {
        var result = SupportedAcceptLanguageResolver.Resolve(acceptLanguage);

        Assert.Equal(HelpLanguages.DefaultLanguage, result);
    }
}
