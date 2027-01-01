using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Tests.TestHelpers;

namespace FinanceManager.Tests.E2E;

/// <summary>Shared legacy-data adjustments of the restart fixtures.</summary>
internal static class ReconciliationRestartFixtureData
{
    /// <summary>Sets the deterministic browser assertion language of the legacy owner.</summary>
    /// <param name="db">Entity-Framework-Kontext der Testdatenbank.</param>
    /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
    public static void SetLegacyUserEnglish(AppDbContext db, Guid userId)
    {
        db.Users.Single(u => u.Id == userId).SetPreferredLanguage("en");
    }
}

/// <summary>
/// Legacy fixture whose first server process boots without the background-task runner. It is used for
/// the pending-run cold-start injection: migration and bootstrap still create the run, but no executor
/// can pick it up before the deliberate process end.
/// </summary>
public sealed class ReconciliationPendingStartFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Creates the fixture with the runner disabled.</summary>
    public ReconciliationPendingStartFixture()
        : base(new Dictionary<string, string> { ["BackgroundTasks__Enabled"] = "false" })
    {
    }

    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Legacy fixture with 300 additional inconsistent accounts and a disabled initial runner. The test
/// first lets migration/bootstrap capture everything while nothing is corrected, then enables the
/// runner for the controlled correction phase that is interrupted by a hard process end.
/// </summary>
public sealed class ReconciliationManyAccountsFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Number of additional inconsistent accounts, exactly as required by injection F1.</summary>
    public const int AdditionalAccountCount = 300;

    /// <summary>Creates the fixture with the runner disabled initially.</summary>
    public ReconciliationManyAccountsFixture()
        : base(new Dictionary<string, string> { ["BackgroundTasks__Enabled"] = "false" })
    {
    }

    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);
        for (var index = 0; index < AdditionalAccountCount; index++)
        {
            var account = new Account(content.UserId, AccountType.Giro, $"InterruptGiro{index:000}", null, content.BankContactId);
            account.AdjustBalance(1_000.00m + index);
            db.Add(account);
            db.Add(new Posting(
                Guid.NewGuid(),
                PostingKind.Bank,
                account.Id,
                null,
                null,
                null,
                new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                10.00m + (index % 7)));
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Small legacy fixture used for failure/manual-rebuild/restart coverage. The disabled initial runner
/// separates bootstrap capture from the failure injection so the test controls exactly when correction starts.
/// </summary>
public sealed class ReconciliationFailureRebuildFixture : ReconciliationUpgradeWebAppFixture
{
    /// <summary>Creates the fixture with the runner disabled initially.</summary>
    public ReconciliationFailureRebuildFixture()
        : base(new Dictionary<string, string> { ["BackgroundTasks__Enabled"] = "false" })
    {
    }

    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);

        // A zero-valued Valuta row deliberately suppresses the startup schema patcher's automatic
        // aggregate-rebuild enqueue without changing any reconciliation expectation: an amount of
        // zero creates no aggregate deviation, and the manual rebuild later replaces the row set
        // completely. Without this sentinel the FIFO background runner would execute the queued
        // rebuild immediately after the deliberately failed reconciliation, racing the manual UI
        // rebuild this fixture is meant to prove.
        db.Add(new PostingAggregate(
            PostingKind.Bank,
            content.AccountId,
            null,
            null,
            null,
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Month,
            dateKind: AggregateDateKind.Valuta));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Legacy fixture for the interrupted recovery scenario. The standard divergent account is enough:
/// the scenario exercises the file states before migration, not a large reconciliation workload.
/// </summary>
public sealed class ReconciliationRecoveryFixture : ReconciliationUpgradeWebAppFixture
{
    /// <inheritdoc />
    private protected override Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
    {
        ReconciliationRestartFixtureData.SetLegacyUserEnglish(db, content.UserId);
        return Task.CompletedTask;
    }
}
