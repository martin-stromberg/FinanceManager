using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Diagnostic probe for issue #680: runs the real UI login flow and dumps the non-sensitive
/// AuthHandoff event sequence into a file under TestResults for offline analysis of the nominal
/// prerender-to-circuit handoff (event ordering, duplicate restores, restore resolutions).
/// Not an assertion test - the assertions live in <see cref="LoginHandoffPlaywrightTests"/>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class HandoffDiagnosticsProbe
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="HandoffDiagnosticsProbe"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture.</param>
    public HandoffDiagnosticsProbe(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Dumps the AuthHandoff diagnostic event sequence of one real UI login into a file.</summary>
    [Fact]
    public async Task DumpHandoffEventSequence()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"probe-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password);

        var logOffset = _fixture.GetServerLogOffset();
        await auth.LoginThroughUiAsync(username, password);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForTimeoutAsync(3000);

        var logs = _fixture.GetServerLogsSince(logOffset);
        var events = Regex.Matches(logs, @"[^\n]*AuthHandoff\.[^\n]*").Select(m => m.Value).ToList();
        var artifactDir = Path.Combine(GetRepoRoot(), "TestResults", "E2E", "artifacts");
        Directory.CreateDirectory(artifactDir);
        var file = Path.Combine(artifactDir, $"handoff-events-{Guid.NewGuid():N}.log");
        await File.WriteAllLinesAsync(file, events, TestContext.Current.CancellationToken);

        // Keep the probe assertion-free but not vacuous: the file must have captured the flow.
        Assert.True(events.Count > 0, $"No AuthHandoff events captured; see server logs. File: {file}");
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "FinanceManager.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
