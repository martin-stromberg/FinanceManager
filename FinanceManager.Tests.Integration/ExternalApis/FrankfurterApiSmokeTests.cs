using FinanceManager.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FinanceManager.Tests.Integration.ExternalApis;

/// <summary>
/// Opt-in live smoke tests against the real Frankfurter API (<c>api.frankfurter.dev</c>).
/// They verify the actual external API contract the provider depends on — most importantly
/// that the configured server root plus the provider-owned <c>/v1</c> version segment forms
/// a working endpoint. Mock-based unit tests cannot detect upstream API drift: the 2026-12
/// drift (endpoints moved below <c>/v1</c>, versionless paths now answer HTTP 404) broke
/// every live FX retrieval while the entire mocked suite stayed green.
/// </summary>
/// <remarks>
/// These tests are network-dependent and therefore strictly opt-in: they skip themselves
/// at runtime unless the environment variable <c>FM_LIVE_EXTERNAL_API_TESTS</c> is set to
/// <c>1</c>/<c>true</c>. CI never sets it (the integration suite runs in CI without a trait
/// filter, so trait marking alone would not keep them out of CI).
/// Run manually, e.g. PowerShell:
/// <c>$env:FM_LIVE_EXTERNAL_API_TESTS=1; dotnet test FinanceManager.Tests.Integration -- --filter-class FinanceManager.Tests.Integration.ExternalApis.FrankfurterApiSmokeTests</c>
/// </remarks>
public sealed class FrankfurterApiSmokeTests
{
    private const string EnableVariable = "FM_LIVE_EXTERNAL_API_TESTS";

    private static void SkipUnlessLiveEnabled()
    {
        var value = Environment.GetEnvironmentVariable(EnableVariable);
        if (!string.Equals(value, "1", StringComparison.Ordinal)
            && !string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Skip($"Live external API tests are opt-in; set {EnableVariable}=1 to run them against the real Frankfurter API.");
        }
    }

    private sealed class SimpleHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new() { Timeout = TimeSpan.FromSeconds(20) };
    }

    private static FrankfurterFxRateProvider NewLiveProvider()
    {
        // Deliberately the default options: the production default configuration must be
        // sufficient to reach the real API — a required override would itself be a defect.
        return new FrankfurterFxRateProvider(
            new SimpleHttpClientFactory(),
            NullLogger<FrankfurterFxRateProvider>.Instance,
            Options.Create(new FxOptions()));
    }

    /// <summary>
    /// The real <c>latest</c> endpoint answers with a usable ECB reference rate when the
    /// provider builds its URL from the default configuration (server root + owned
    /// <c>/v1</c> segment).
    /// </summary>
    [Fact]
    public async Task GetLatestRateAsync_RealApi_ReturnsUsableRate()
    {
        SkipUnlessLiveEnabled();
        var provider = NewLiveProvider();

        var rate = await provider.GetLatestRateAsync("USD", TestContext.Current.CancellationToken);

        Assert.NotNull(rate);
        Assert.Equal("Frankfurter", rate.Source);
        Assert.True(rate.RatePerEur > 0m, $"Expected a positive USD-per-EUR rate, got {rate.RatePerEur}");
        Assert.True(rate.Date <= DateTime.UtcNow.Date, $"Rate date {rate.Date:yyyy-MM-dd} lies in the future");
        Assert.True(rate.Date > DateTime.UtcNow.Date.AddDays(-14), $"Rate date {rate.Date:yyyy-MM-dd} is implausibly old for a 'latest' endpoint");
    }

    /// <summary>
    /// The real dated endpoint serves a fixed past business day — the exact path shape
    /// (<c>/v1/{yyyy-MM-dd}</c>) whose drift caused the production outage.
    /// </summary>
    [Fact]
    public async Task GetRateAsync_RealApiDatedEndpoint_ReturnsRateAtOrBeforeRequestedDate()
    {
        SkipUnlessLiveEnabled();
        var provider = NewLiveProvider();
        // 2026-12-21 is a Monday and ECB publication day; the API may legitimately answer
        // with the previous business day, so the assertion is "at or before", not exact.
        var requested = new DateTime(2026, 12, 21);

        var rate = await provider.GetRateAsync("USD", requested, TestContext.Current.CancellationToken);

        Assert.NotNull(rate);
        Assert.Equal("Frankfurter", rate.Source);
        Assert.True(rate.RatePerEur > 0m);
        Assert.True(rate.Date <= requested, $"Rate date {rate.Date:yyyy-MM-dd} must not be after the requested {requested:yyyy-MM-dd}");
        Assert.True(rate.Date >= requested.AddDays(-7), $"Rate date {rate.Date:yyyy-MM-dd} implausibly far before the requested {requested:yyyy-MM-dd}");
    }

    /// <summary>
    /// The versionless path shape must stay dead: if the API ever serves it again with a
    /// redirect or success status, the contract assumptions of the provider normalization
    /// deserve re-examination. This informational assertion pins the drift state observed
    /// in December 2026 (HTTP 404 without <c>/v1</c>).
    /// </summary>
    [Fact]
    public async Task VersionlessEndpoint_RealApi_RemainsUnavailable()
    {
        SkipUnlessLiveEnabled();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        using var response = await http.GetAsync("https://api.frankfurter.dev/2026-12-21?from=EUR&to=USD", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}
