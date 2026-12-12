using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Decisive reproduction test for the issue #680 root cause: with the internal API client addressed
/// through an origin-crossing redirect (the production reverse-proxy hairpin condition), outgoing
/// requests demonstrably carry a bearer token at the handler (<c>AuthHandoff.InternalApiRequest
/// TokenPresent=True</c>) yet arrive without it and are answered 401 - proving that the token is
/// stripped in transit by .NET redirect handling, not missing in the circuit.
/// <para>
/// Scope note (review-code finding 5): this is a pure <b>mechanism probe</b> of the redirect-stripping
/// primitive with no regression claim - it deliberately points <c>Api:BaseAddress</c> at the redirector
/// and therefore never exercises the repaired default derivation. The positive regression proof lives
/// in <see cref="LoginHandoffReverseProxyRootPlaywrightTests"/> and
/// <see cref="LoginHandoffReverseProxyPathBasePlaywrightTests"/>, which run the production proxy
/// topology with <c>Api:BaseAddress</c> unset.
/// </para>
/// </summary>
[Collection(HairpinRedirectCollection.Name)]
public sealed class LoginHandoffHairpinPlaywrightTests
{
    private readonly HairpinRedirectWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginHandoffHairpinPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Isolated fixture with the internal API client behind the redirector.</param>
    public LoginHandoffHairpinPlaywrightTests(HairpinRedirectWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// After a real UI login, internal API requests must provably carry tokens at the outgoing handler
    /// while the dashboard data load fails server-side under the hairpin redirect condition.
    /// </summary>
    [Fact]
    public async Task LoginThroughUi_HairpinRedirect_BearerStrippedInTransit()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"hairpin-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password);

        var logOffset = _fixture.GetServerLogOffset();
        await auth.LoginThroughUiAsync(username, password);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Synchronize against the asynchronously captured server output (iteration 3 review): both
        // sides of the proof must be present before evaluation - the outgoing token evidence AND at
        // least one internal 401 classification. This is condition-driven polling with immediate
        // return once satisfied, not a fixed sleep; stdout/stderr draining can lag behind the
        // browser-side NetworkIdle state, so a one-shot read could falsify the probe either way.
        var logs = await _fixture.WaitForServerLogsSinceAsync(logOffset, snapshot =>
            Regex.IsMatch(snapshot, @"AuthHandoff\.InternalApiRequest TokenPresent=True")
            && Regex.IsMatch(snapshot, @"AuthHandoff\.ServerRequestClassification InternalMarker=True[^\n]*StatusCode=401[^\n]*"),
            TimeSpan.FromSeconds(20));

        // Outgoing side: the circuit/provider DID have a token and attached it (non-sensitive boolean).
        Assert.Matches(@"AuthHandoff\.InternalApiRequest TokenPresent=True", logs);

        // Incoming side: requests with the internal marker were nevertheless answered 401 -
        // the bearer token never arrived, although it was attached when the request left the handler.
        var internal401 = Regex.Matches(logs,
            @"AuthHandoff\.ServerRequestClassification InternalMarker=True[^\n]*StatusCode=401[^\n]*");
        Assert.True(internal401.Count > 0,
            "Expected internal API requests answered with 401 under the hairpin redirect condition "
            + "(bearer stripped by origin-crossing redirect), but none were observed. "
            + "If this fails after a fix that makes internal API calls bypass the public redirect path, "
            + "the reproduction premise changed.");
    }
}
