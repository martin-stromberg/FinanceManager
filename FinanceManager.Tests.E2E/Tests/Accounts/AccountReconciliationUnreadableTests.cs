using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser end-to-end coverage of the unreadable-values scenario (injection F18, L3, scenario 13):
/// one account carries a text-corrupt aggregate amount (canonical truth computable, corrected) and a
/// second account carries a text-corrupt posting amount (no canonical truth, unchanged). The run ends
/// failed with the target-unreadable code, the protocol evidences raw text instead of zeros, and the
/// user-triggered aggregate rebuild runs through despite the corrupt values.
/// </summary>
public sealed class AccountReconciliationUnreadableTests
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);

    /// <summary>
    /// Task 170 / scenario 13 (L3, F18): the failure notification is visible, the protocol shows the
    /// raw unreadable evidence instead of fabricated zeros, the unreconcilable account keeps its
    /// balance, and the rebuild started through the real setup ribbon completes for the other accounts.
    /// </summary>
    [Fact]
    public async Task UnreadableValues_ShouldFailRunWithEvidence_AndAllowRebuild()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationUnreadableValuesFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        // E4: the run ends failed with the target-unreadable code; the other accounts still finish.
        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Failed,
            RunTimeout,
            ct);
        Assert.Equal(AccountReconciliationErrorCodes.TargetUnreadable, run.LastErrorCode);

        var entries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, run.Id, ct);
        Assert.Equal(3, entries.Count);

        // Account 1: the unreadable aggregate amount was evidenced and corrected because the target
        // was computable - the entry completes with the raw text preserved in its detail rows.
        var aggregateEntry = Assert.Single(entries, e => e.AccountId == fixture.UnreadableAggregateAccountId);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, aggregateEntry.Status);
        var aggregateDetails = await ReconciliationE2eDatabase.GetAggregateDetailsAsync(fixture.DatabasePath, aggregateEntry.Id, ct);
        var unreadableDetail = Assert.Single(aggregateDetails, d => d.Kind == AggregateDeviationKind.Unreadable);
        Assert.Equal(ReconciliationUnreadableValuesFixture.CorruptAggregateText, unreadableDetail.RawValue);

        // Account 2: no canonical truth - the entry stays captured without a target value, the
        // account balance is never touched.
        var postingEntry = Assert.Single(entries, e => e.AccountId == fixture.UnreadablePostingAccountId);
        Assert.Equal(AccountReconciliationEntryStatus.Captured, postingEntry.Status);
        Assert.Null(postingEntry.NewBalance);
        Assert.Null(postingEntry.Difference);
        Assert.Equal(75.00m, postingEntry.PreviousBalance);

        // The standard legacy account completed normally despite the broken sibling accounts.
        var legacyEntry = Assert.Single(entries, e => e.AccountId == content.AccountId);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, legacyEntry.Status);
        Assert.Equal(999.99m, legacyEntry.PreviousBalance);
        Assert.Equal(250.75m, legacyEntry.NewBalance);

        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            Assert.Equal(75.00m, (await db.Accounts.FindAsync([fixture.UnreadablePostingAccountId], ct))!.CurrentBalance);
            Assert.Equal(250.75m, (await db.Accounts.FindAsync([content.AccountId], ct))!.CurrentBalance);
        }

        // The failure notification reaches the owner through the real browser home page.
        var failureNotification = await ReconciliationE2eDatabase.WaitForNotificationAsync(fixture.DatabasePath, content.UserId, TimeSpan.FromSeconds(30), ct);
        Assert.StartsWith("account-reconciliation:failed:", failureNotification.TriggerEventKey);
        Assert.Contains("will continue on the next application start", failureNotification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account reconciliation failed", homeText);

        // The protocol evidences the raw text instead of a fabricated zero, and the unreconcilable
        // account is visibly named with its not-computable state.
        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(session, "Account reconciliation failed");
        var listText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains(ReconciliationUnreadableValuesFixture.UnreadableAggregateAccountName, listText);
        Assert.Contains(ReconciliationUnreadableValuesFixture.UnreadablePostingAccountName, listText);
        Assert.Contains("not reconcilable", listText);

        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, ReconciliationUnreadableValuesFixture.UnreadableAggregateAccountName);
        var detailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Unreadable", detailText);
        Assert.Contains($"unreadable (stored value: {ReconciliationUnreadableValuesFixture.CorruptAggregateText})", detailText);

        // Real user path: open the setup card and start the aggregate rebuild through its ribbon
        // action; the rebuild runs through although the corrupt posting still exists.
        await session.Page.GotoAsync("card/setup");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        // The reconciliation already corrected the correctable rows, so count alone cannot prove the
        // rebuild: the proof is the identity exchange of the rows. The rebuild deletes and recreates
        // every aggregate row of the user, so no pre-rebuild row id may survive it.
        HashSet<Guid> preRebuildIds;
        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            preRebuildIds = (await db.PostingAggregates.AsNoTracking()
                .Where(a => a.AccountId == fixture.UnreadableAggregateAccountId)
                .Select(a => a.Id)
                .ToListAsync(ct)).ToHashSet();
        }
        var diagnosticDump = await DumpAggregateRowsAsync(fixture.DatabasePath, fixture.UnreadableAggregateAccountId, ct);
        Assert.True(preRebuildIds.Count > 0, $"Expected corrected aggregate rows for account 1. Raw rows: {diagnosticDump}");

        var rebuildButton = session.Page.Locator("button#RebuildAggregates").First;
        await rebuildButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await rebuildButton.ClickAsync();

        // The rebuild rewrites the correctable aggregate rows: account 1 ends with completely
        // recreated period rows of its posting, while account 2 stays balance-untouched (E4).
        var rebuildFinished = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            await using var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath);
            var account1Ids = await db.PostingAggregates.AsNoTracking()
                .Where(a => a.AccountId == fixture.UnreadableAggregateAccountId)
                .Select(a => a.Id)
                .ToListAsync(ct);
            var account2 = await db.Accounts.AsNoTracking()
                .SingleAsync(a => a.Id == fixture.UnreadablePostingAccountId, ct);
            var corruptRows = await CountCorruptAmountRowsAsync(fixture.DatabasePath, ct);
            return account1Ids.Count >= 8
                && account1Ids.All(id => !preRebuildIds.Contains(id))
                && account2.CurrentBalance == 75.00m
                && corruptRows == 0;
        }, TimeSpan.FromSeconds(60), ct);
        Assert.True(rebuildFinished, "The user-triggered rebuild did not run through with the expected recreated rows.");

        // The protocol with its immutable evidence is not rewritten by the rebuild.
        var afterRebuildEntry = Assert.Single(
            await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, run.Id, ct),
            e => e.AccountId == fixture.UnreadableAggregateAccountId);
        var afterRebuildDetails = await ReconciliationE2eDatabase.GetAggregateDetailsAsync(fixture.DatabasePath, afterRebuildEntry.Id, ct);
        Assert.Contains(afterRebuildDetails, d => d.Kind == AggregateDeviationKind.Unreadable && d.RawValue == ReconciliationUnreadableValuesFixture.CorruptAggregateText);
    }

    private static async Task<string> DumpAggregateRowsAsync(string databasePath, Guid accountId, CancellationToken ct)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Kind, DateKind, Period, PeriodStart, Amount FROM PostingAggregates WHERE AccountId = $id";
        command.Parameters.AddWithValue("$id", accountId.ToString().ToUpperInvariant());
        var rows = new System.Text.StringBuilder();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Append(System.Globalization.CultureInfo.InvariantCulture, $"[{reader.GetValue(0)}|k{reader.GetValue(1)}|dk{reader.GetValue(2)}|p{reader.GetValue(3)}|{reader.GetValue(4)}|{reader.GetValue(5)}]");
        }
        return rows.Length == 0 ? "<none>" : rows.ToString();
    }

    private static async Task<long> CountCorruptAmountRowsAsync(string databasePath, CancellationToken ct)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM PostingAggregates WHERE Amount = '{ReconciliationUnreadableValuesFixture.CorruptAggregateText}'";
        var value = await command.ExecuteScalarAsync(ct);
        return System.Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
