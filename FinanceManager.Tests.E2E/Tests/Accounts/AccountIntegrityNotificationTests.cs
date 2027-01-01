using FinanceManager.Domain.Accounts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser end-to-end coverage of the read-only integrity monitor: a deliberately injected balance or
/// aggregate divergence is detected by two identical measurements, reported to the owning user and
/// never corrected. Database probes synchronize the asynchronous monitor passes and prove the
/// correction abstinence; the browser proves the visible warning path up to the opened account.
/// </summary>
public sealed class AccountIntegrityNotificationTests
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan MonitorTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Task 164 / scenario 2: after the completed reconciliation the carried-forward balance is
    /// deliberately damaged. The monitor reports the divergence to the owner without touching it;
    /// the notification opens the account card and the deviating balance survives further monitor
    /// passes unchanged.
    /// </summary>
    [Fact]
    public async Task BalanceDivergence_ShouldNotifyOwner_WithoutCorrectingTheAccount()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationIntegrityFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        Assert.Equal(1, run.BalanceDeviationCount);
        await AssertBalanceAsync(fixture.DatabasePath, content.AccountId, 250.75m, ct);

        // Controlled damage of the carried-forward balance, exactly like real-world storage
        // corruption: the raw posting truth (250.75) no longer matches the balance.
        await ExecuteNonQueryAsync(
            fixture.DatabasePath,
            $"UPDATE Accounts SET CurrentBalance = '255.75' WHERE Id = '{content.AccountId.ToString().ToUpperInvariant()}'",
            ct);

        await fixture.StopServerAsync();
        await fixture.RestartServerAsync(ReconciliationMonitorEnvironments.ShortIntervalMonitor);

        var notification = await WaitForIntegrityNotificationAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.StartsWith($"account-integrity:{content.AccountId}:", notification.TriggerEventKey);
        Assert.Contains("GiroLegacy", notification.Title);
        Assert.Contains("differs", notification.Message);
        Assert.Contains("No data was changed", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account integrity deviation", homeText);
        Assert.Contains("GiroLegacy", homeText);
        Assert.Contains("No data was changed", homeText);

        // The visible Open action leads to the account card of the diverging account.
        var item = session.Page.Locator(".notif-item", new() { HasText = "Account integrity deviation" });
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await item.Locator("button.notif-open").ClickAsync();
        await session.Page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains($"/card/accounts/{content.AccountId}", StringComparison.OrdinalIgnoreCase));
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        var cardText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", cardText);

        // Correction abstinence: even after the browser flow (several further monitor passes) the
        // damaged balance is untouched - the monitor never corrects and never starts a rebuild.
        await AssertBalanceAsync(fixture.DatabasePath, content.AccountId, 255.75m, ct);
        var entries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, run.Id, ct);
        var entry = Assert.Single(entries);
        Assert.Equal(999.99m, entry.PreviousBalance);
        Assert.Equal(250.75m, entry.NewBalance);
    }

    /// <summary>
    /// Task 165 / scenario 3 (T1): one stored aggregate row is deliberately damaged and a second one
    /// deleted after the completed reconciliation. The monitor reports exactly two diverging period
    /// values, the notification opens the account, and the damaged aggregate rows are never rewritten.
    /// </summary>
    [Fact]
    public async Task AggregateDivergence_ShouldNotifyOwner_WithoutCorrectingAggregates()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationIntegrityFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        Assert.Equal(8, run.AggregateDeviationCount);

        List<(Guid Id, decimal Amount)> rows;
        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            rows = await db.PostingAggregates.AsNoTracking()
                .Where(a => a.AccountId == content.AccountId)
                .OrderBy(a => a.PeriodStart)
                .Select(a => new ValueTuple<Guid, decimal>(a.Id, a.Amount))
                .ToListAsync(ct);
        }
        Assert.True(rows.Count >= 2, "The reconciled legacy account must carry aggregate rows before the controlled damage.");

        var changedRow = rows[0];
        var deletedRow = rows[1];
        var damagedAmount = changedRow.Amount + 5.00m;
        await ExecuteNonQueryAsync(
            fixture.DatabasePath,
            $"UPDATE PostingAggregates SET Amount = '{damagedAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}' WHERE Id = '{changedRow.Id.ToString().ToUpperInvariant()}';" +
            $"DELETE FROM PostingAggregates WHERE Id = '{deletedRow.Id.ToString().ToUpperInvariant()}'",
            ct);

        await fixture.StopServerAsync();
        await fixture.RestartServerAsync(ReconciliationMonitorEnvironments.ShortIntervalMonitor);

        var notification = await WaitForIntegrityNotificationAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.Contains("GiroLegacy", notification.Title);
        Assert.Contains("diverging period values: 2", notification.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("No data was changed", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account integrity deviation", homeText);
        Assert.Contains("diverging period values: 2", homeText, StringComparison.OrdinalIgnoreCase);

        var item = session.Page.Locator(".notif-item", new() { HasText = "Account integrity deviation" });
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await item.Locator("button.notif-open").ClickAsync();
        await session.Page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains($"/card/accounts/{content.AccountId}", StringComparison.OrdinalIgnoreCase));
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        var cardText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", cardText);

        // The monitor corrects nothing: the damaged row keeps its wrong amount and the deleted row
        // stays deleted even after the browser flow spanned several further monitor passes.
        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            var damaged = await db.PostingAggregates.AsNoTracking()
                .SingleOrDefaultAsync(a => a.Id == changedRow.Id, ct);
            Assert.NotNull(damaged);
            Assert.Equal(damagedAmount, damaged!.Amount);
            Assert.False(await db.PostingAggregates.AsNoTracking().AnyAsync(a => a.Id == deletedRow.Id, ct),
                "The deliberately deleted aggregate row must not reappear: the monitor never corrects or rebuilds.");
        }

        // The balance itself stayed consistent all along; the notification is an aggregate-only finding.
        await AssertBalanceAsync(fixture.DatabasePath, content.AccountId, 250.75m, ct);
    }

    /// <summary>
    /// Task 166 / scenario 11 and injection F15 (T5): the browser connection is interrupted through
    /// the test reverse proxy while the divergence is detected and persisted server-side. After the
    /// connection returns and the user reloads, exactly one integrity notification is visible, and
    /// its Open target is reachable.
    /// </summary>
    [Fact]
    public async Task ConnectionInterruption_ShouldPreserveNotification_UntilReloadAfterReconnect()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationIntegrityProxyFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var initialHomeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.DoesNotContain("Account integrity deviation", initialHomeText);

        // Client-facing connection down: open circuit and pending requests end without answer.
        await fixture.Proxy.InterruptAsync();
        Assert.True(fixture.Proxy.IsInterrupted);

        await ExecuteNonQueryAsync(
            fixture.DatabasePath,
            $"UPDATE Accounts SET CurrentBalance = '255.75' WHERE Id = '{content.AccountId.ToString().ToUpperInvariant()}'",
            ct);

        // The detection and persistence are purely server-side: the notification must exist within
        // 20 seconds although the browser connection is still interrupted.
        var notification = await WaitForIntegrityNotificationAsync(fixture.DatabasePath, content.UserId, ct);

        fixture.Proxy.Resume();
        Assert.False(fixture.Proxy.IsInterrupted);

        await session.Page.ReloadAsync();
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);

        var item = session.Page.Locator(".notif-item", new() { HasText = "Account integrity deviation" });
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        // Exactly one warning - neither duplicated nor lost across the interrupted connection.
        Assert.Equal(1, await session.Page.Locator(".notif-item", new() { HasText = "Account integrity deviation" }).CountAsync());
        var notifications = await WaitForSingleIntegrityNotificationRowAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.Equal(notification.TriggerEventKey, notifications.TriggerEventKey);

        await item.Locator("button.notif-open").ClickAsync();
        await session.Page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains($"/card/accounts/{content.AccountId}", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        var cardText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", cardText);

        // The monitor corrected nothing even though the finding was confirmed and reported.
        await AssertBalanceAsync(fixture.DatabasePath, content.AccountId, 255.75m, ct);
    }

    private static async Task AssertBalanceAsync(string databasePath, Guid accountId, decimal expected, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var account = await db.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId, ct);
        Assert.Equal(expected, account.CurrentBalance);
    }

    private static async Task<Domain.Notifications.Notification> WaitForIntegrityNotificationAsync(
        string databasePath,
        Guid ownerUserId,
        CancellationToken ct)
    {
        Domain.Notifications.Notification? notification = null;
        var found = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            notification = await ReconciliationE2eDatabase.GetNotificationAsync(databasePath, ownerUserId, "account-integrity:", ct);
            return notification != null;
        }, MonitorTimeout, ct);
        if (!found || notification == null)
        {
            throw new TimeoutException($"The integrity notification of user {ownerUserId} did not appear within {MonitorTimeout}.");
        }
        return notification;
    }

    private static async Task<Domain.Notifications.Notification> WaitForSingleIntegrityNotificationRowAsync(
        string databasePath,
        Guid ownerUserId,
        CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var rows = await db.Notifications.AsNoTracking()
            .Where(n => n.OwnerUserId == ownerUserId && n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-integrity:"))
            .ToListAsync(ct);
        return Assert.Single(rows);
    }

    private static async Task ExecuteNonQueryAsync(string databasePath, string sql, CancellationToken ct)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }
}
