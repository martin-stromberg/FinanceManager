using System.Text;
using System.Text.Json;
using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Backups;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Backups;

/// <summary>
/// Covers backup export and restore of the account reconciliation protocol: optional sections,
/// replacement and merge semantics, evidence capture around a restore, id remapping and notification
/// target remapping.
/// </summary>
public sealed class AccountReconciliationBackupRestoreTests
{
    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "FinanceManager.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private static AppDbContext CreateDb(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static global::SetupImportService CreateImportService(AppDbContext db, Mock<IPostingAggregateService>? aggregateMock = null, IAccountReconciliationBaselineService? reconciliationBaselineService = null)
    {
        aggregateMock ??= new Mock<IPostingAggregateService>();
        aggregateMock
            .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var statementDraftMock = new Mock<IStatementDraftService>();
        return new global::SetupImportService(
            db,
            statementDraftMock.Object,
            aggregateMock.Object,
            NullLogger<global::SetupImportService>.Instance,
            reconciliationBaselineService: reconciliationBaselineService);
    }

    private static async Task ImportPayloadAsync(AppDbContext db, Guid userId, object data, bool replaceExisting, IAccountReconciliationBaselineService? reconciliationBaselineService = null)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId, TestContext.Current.CancellationToken))
        {
            AddUser(db, userId, $"user-{userId:N}");
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(data);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        await CreateImportService(db, reconciliationBaselineService: reconciliationBaselineService).ImportAsync(userId, stream, replaceExisting, TestContext.Current.CancellationToken);
    }

    private static User AddUser(AppDbContext db, Guid id, string name)
    {
        var user = new User(name, "test-password-hash") { Id = id };
        db.Users.Add(user);
        return user;
    }

    private sealed record ProtocolFixture(
        AccountReconciliationRun Run,
        AccountReconciliationEntry Entry,
        AccountReconciliationAggregateEntry WrongDetail,
        AccountReconciliationAggregateEntry UnreadableDetail);

    private static ProtocolFixture CreateProtocol(Guid userId)
    {
        var run = new AccountReconciliationRun(userId);
        var accountId = Guid.NewGuid();
        var entry = new AccountReconciliationEntry(
            userId,
            run.Id,
            accountId,
            "Girokonto",
            100m,
            null,
            125.50m,
            AccountReconciliationBaselineSource.Existing,
            wrongAggregateCount: 1,
            missingAggregateCount: 1,
            surplusAggregateCount: 0,
            unreadableAggregateCount: 1,
            largestAggregateDifference: 25.50m);
        entry.Complete(25.50m);
        var periodStart = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var wrongDetail = new AccountReconciliationAggregateEntry(
            userId,
            entry.Id,
            AggregateDateKind.Valuta,
            AggregatePeriod.Month,
            periodStart,
            AggregateDeviationKind.WrongAmount,
            80m,
            null,
            100m);
        var unreadableDetail = new AccountReconciliationAggregateEntry(
            userId,
            entry.Id,
            null,
            null,
            null,
            AggregateDeviationKind.Unreadable,
            null,
            "unlesbar",
            null);
        run.Complete(1, 1, 2, 0);
        return new ProtocolFixture(run, entry, wrongDetail, unreadableDetail);
    }

    /// <summary>
    /// A backup containing a reconciliation run restores run, entries and aggregate details with their
    /// ids and all protocol values, including unreadable-value evidence. Running/failed states are the
    /// only states normalized back to pending; this fixture uses a completed run so every value must
    /// survive verbatim.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldPreserveProtocol_WhenBackupContainsRun()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            var fixture = CreateProtocol(userId);
            var runDto = fixture.Run.ToBackupDto();
            var entryDto = fixture.Entry.ToBackupDto();
            var wrongDto = fixture.WrongDetail.ToBackupDto();
            var unreadableDto = fixture.UnreadableDetail.ToBackupDto();
            var data = new
            {
                AccountReconciliationRuns = new[] { runDto },
                AccountReconciliationEntries = new[] { entryDto },
                AccountReconciliationAggregateEntries = new[] { wrongDto, unreadableDto },
                AccountReconciliationBootstrap = AccountReconciliationBootstrap.CreateOpen().ToBackupDto()
            };

            await ImportPayloadAsync(db, userId, data, replaceExisting: true);

            var importedRun = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == userId, TestContext.Current.CancellationToken);
            Assert.Equal(runDto.Id, importedRun.Id);
            Assert.Equal(userId, importedRun.OwnerUserId);
            Assert.Equal(AccountReconciliationStatus.Completed, importedRun.Status);
            Assert.Equal(runDto.AttemptCount, importedRun.AttemptCount);
            Assert.Equal(runDto.AccountCount, importedRun.AccountCount);
            Assert.Equal(runDto.BalanceDeviationCount, importedRun.BalanceDeviationCount);
            Assert.Equal(runDto.AggregateDeviationCount, importedRun.AggregateDeviationCount);
            Assert.Equal(runDto.UnresolvedAccountCount, importedRun.UnresolvedAccountCount);
            Assert.Null(importedRun.RestoreStartedUtc);

            var importedEntry = await db.AccountReconciliationEntries.AsNoTracking().SingleAsync(e => e.RunId == importedRun.Id, TestContext.Current.CancellationToken);
            Assert.Equal(entryDto.Id, importedEntry.Id);
            Assert.Equal(entryDto.AccountId, importedEntry.AccountId);
            Assert.Equal(entryDto.AccountName, importedEntry.AccountName);
            Assert.Equal(entryDto.PreviousBalance, importedEntry.PreviousBalance);
            Assert.Equal(entryDto.NewBalance, importedEntry.NewBalance);
            Assert.Equal(entryDto.Difference, importedEntry.Difference);
            Assert.Equal(entryDto.WrongAggregateCount, importedEntry.WrongAggregateCount);
            Assert.Equal(entryDto.MissingAggregateCount, importedEntry.MissingAggregateCount);
            Assert.Equal(entryDto.UnreadableAggregateCount, importedEntry.UnreadableAggregateCount);
            Assert.Equal(entryDto.AppliedBalanceDelta, importedEntry.AppliedBalanceDelta);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, importedEntry.Status);

            var importedDetails = await db.AccountReconciliationAggregateEntries.AsNoTracking()
                .Where(d => d.EntryId == importedEntry.Id)
                .OrderBy(d => d.Kind)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, importedDetails.Count);
            Assert.Contains(importedDetails, d => d.Id == wrongDto.Id
                && d.DateKind == wrongDto.DateKind
                && d.Period == wrongDto.Period
                && d.PeriodStart == wrongDto.PeriodStart
                && d.PreviousAmount == wrongDto.PreviousAmount
                && d.NewAmount == wrongDto.NewAmount
                && d.Difference == wrongDto.Difference);
            Assert.Contains(importedDetails, d => d.Id == unreadableDto.Id
                && d.Kind == AggregateDeviationKind.Unreadable
                && d.RawValue == unreadableDto.RawValue
                && d.PreviousAmount == null
                && d.NewAmount == null);
        }
    }

    /// <summary>
    /// An old backup without the optional reconciliation sections neither deletes the existing protocol
    /// nor triggers a second run. The pre-restore account is captured before deletion and the restored
    /// account is captured with the backup balance before the final rebuild.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldKeepProtocolAndCaptureOldAndRestoredBalances_WhenBackupIsOld()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "restore-user");
            var bank = new Contact(userId, "Alte Bank", ContactType.Bank, null);
            db.Contacts.Add(bank);
            var oldAccount = new Account(userId, AccountType.Giro, "Altbestand", null, bank.Id);
            oldAccount.AdjustBalance(999.99m);
            db.Accounts.Add(oldAccount);
            var run = new AccountReconciliationRun(userId);
            db.AccountReconciliationRuns.Add(run);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            marker.Complete(1);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var backupAccountId = Guid.NewGuid();
            var data = new
            {
                Accounts = new[]
                {
                    new Account.AccountBackupDto(
                        backupAccountId,
                        userId,
                        AccountType.Giro,
                        "Restorekonto",
                        null,
                        250.75m,
                        Guid.NewGuid(),
                        null,
                        SavingsPlanExpectation.None,
                        DateTime.UtcNow,
                        null)
                }
            };

            await ImportPayloadAsync(db, userId, data, replaceExisting: true);

            Assert.Single(await db.AccountReconciliationRuns.AsNoTracking().Where(r => r.OwnerUserId == userId).ToListAsync(TestContext.Current.CancellationToken));
            var persistedRun = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.Id == run.Id, TestContext.Current.CancellationToken);
            Assert.Null(persistedRun.RestoreStartedUtc);
            Assert.Equal(1, (await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken)).RunCount);

            var restoredAccount = await db.Accounts.AsNoTracking().SingleAsync(a => a.OwnerUserId == userId, TestContext.Current.CancellationToken);
            Assert.Equal(250.75m, restoredAccount.CurrentBalance);
            Assert.NotEqual(backupAccountId, restoredAccount.Id);

            var entries = await db.AccountReconciliationEntries.AsNoTracking()
                .Where(e => e.RunId == run.Id)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, entries.Count);
            Assert.Contains(entries, e => e.AccountId == oldAccount.Id
                && e.BaselineSource == AccountReconciliationBaselineSource.Existing
                && e.PreviousBalance == 999.99m
                && e.NewBalance == 0m);
            Assert.Contains(entries, e => e.AccountId == restoredAccount.Id
                && e.BaselineSource == AccountReconciliationBaselineSource.Restored
                && e.PreviousBalance == 250.75m
                && e.NewBalance == 0m
                && e.WrongAggregateCount == 0
                && e.MissingAggregateCount == 0);
        }
    }

    /// <summary>
    /// A replacing import exchanges an existing run for the backup run. Running and failed backup states
    /// become pending, and an open imported run receives the restore marker of the currently running restore.
    /// </summary>
    [Fact]
    public async Task Import_ShouldReplaceRunAndNormalizeStatus_WhenBackupContainsOpenRun()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "replace-user");
            var existingRun = new AccountReconciliationRun(userId);
            existingRun.Complete(0, 0, 0, 0);
            db.AccountReconciliationRuns.Add(existingRun);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var backupRun = new AccountReconciliationRun(Guid.NewGuid());
            backupRun.Start();
            var backupRestoreMarker = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var backupDto = backupRun.ToBackupDto() with { RestoreStartedUtc = backupRestoreMarker };
            var data = new
            {
                AccountReconciliationRuns = new[] { backupDto },
                AccountReconciliationEntries = Array.Empty<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>(),
                AccountReconciliationAggregateEntries = Array.Empty<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>()
            };

            DateTime? restoreMarkerAtCapture = null;
            var realBaseline = new AccountReconciliationBaselineService(db, NullLogger<AccountReconciliationBaselineService>.Instance);
            var baseline = new Mock<IAccountReconciliationBaselineService>();
            baseline
                .Setup(b => b.EnsureCapturedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns((Guid id, CancellationToken ct) => realBaseline.EnsureCapturedAsync(id, ct));
            baseline
                .Setup(b => b.CaptureRestoredAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(async (Guid id, CancellationToken ct) =>
                {
                    restoreMarkerAtCapture = (await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == id, ct)).RestoreStartedUtc;
                    return await realBaseline.CaptureRestoredAsync(id, ct);
                });

            await ImportPayloadAsync(db, userId, data, replaceExisting: true, reconciliationBaselineService: baseline.Object);

            var imported = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == userId, TestContext.Current.CancellationToken);
            Assert.Equal(backupRun.Id, imported.Id);
            Assert.NotEqual(existingRun.Id, imported.Id);
            Assert.Equal(AccountReconciliationStatus.Pending, imported.Status);
            // The imported open run carries the marker of this restore when CaptureRestoredAsync starts;
            // after the successful capture the marker is cleared again as required for a finished restore.
            Assert.NotNull(restoreMarkerAtCapture);
            Assert.NotEqual(backupRestoreMarker, restoreMarkerAtCapture);
            Assert.Null(imported.RestoreStartedUtc);
            Assert.Equal(backupDto.AttemptCount, imported.AttemptCount);
        }
    }

    /// <summary>
    /// A merging import adopts the protocol when the user does not have a run yet; the unique protocol is
    /// then available for later maintenance instead of being silently dropped.
    /// </summary>
    [Fact]
    public async Task Import_ShouldAdoptRun_WhenMergingWithoutExistingRun()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "merge-adopt-user");
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            marker.Complete(0);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            var backupRun = new AccountReconciliationRun(userId);
            backupRun.Complete(2, 1, 3, 0);
            var data = new
            {
                AccountReconciliationRuns = new[] { backupRun.ToBackupDto() },
                AccountReconciliationEntries = Array.Empty<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>(),
                AccountReconciliationAggregateEntries = Array.Empty<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>()
            };

            await ImportPayloadAsync(db, userId, data, replaceExisting: false);

            var imported = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == userId, TestContext.Current.CancellationToken);
            Assert.Equal(backupRun.Id, imported.Id);
            Assert.Equal(AccountReconciliationStatus.Completed, imported.Status);
            Assert.Null(imported.RestoreStartedUtc);
            Assert.Equal(2, imported.AccountCount);
        }
    }

    /// <summary>
    /// A merging import never replaces or reopens an existing run, even when the backup carries one.
    /// </summary>
    [Fact]
    public async Task Import_ShouldNotReplaceExistingRun_WhenMerging()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "merge-user");
            var existingRun = new AccountReconciliationRun(userId);
            existingRun.Complete(1, 0, 0, 0);
            db.AccountReconciliationRuns.Add(existingRun);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            var backupRun = new AccountReconciliationRun(userId);
            var data = new
            {
                AccountReconciliationRuns = new[] { backupRun.ToBackupDto() },
                AccountReconciliationEntries = Array.Empty<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>(),
                AccountReconciliationAggregateEntries = Array.Empty<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>()
            };

            await ImportPayloadAsync(db, userId, data, replaceExisting: false);

            var runs = await db.AccountReconciliationRuns.AsNoTracking().Where(r => r.OwnerUserId == userId).ToListAsync(TestContext.Current.CancellationToken);
            var persisted = Assert.Single(runs);
            Assert.Equal(existingRun.Id, persisted.Id);
            Assert.Equal(AccountReconciliationStatus.Completed, persisted.Status);
        }
    }

    /// <summary>
    /// Protocol ids already used by another owner are reassigned on import, while dependent run/entry
    /// references follow the reassignment.
    /// </summary>
    [Fact]
    public async Task Import_ShouldAssignNewIds_WhenIdsBelongToAnotherUser()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var importingUser = Guid.NewGuid();
            var otherUser = Guid.NewGuid();
            var fixture = CreateProtocol(importingUser);
            var otherFixture = CreateProtocol(otherUser);

            // Force the other owner's persisted rows to use the same ids as the backup payload by
            // importing them first for the other owner. The import itself preserves free ids, which is
            // exactly what creates the collision for the second import.
            var firstData = new
            {
                AccountReconciliationRuns = new[] { fixture.Run.ToBackupDto() with { OwnerUserId = otherUser } },
                AccountReconciliationEntries = new[] { fixture.Entry.ToBackupDto() with { OwnerUserId = otherUser } },
                AccountReconciliationAggregateEntries = new[]
                {
                    fixture.WrongDetail.ToBackupDto() with { OwnerUserId = otherUser },
                    fixture.UnreadableDetail.ToBackupDto() with { OwnerUserId = otherUser }
                }
            };
            await ImportPayloadAsync(db, otherUser, firstData, replaceExisting: true);
            Assert.True(await db.AccountReconciliationRuns.AnyAsync(r => r.Id == fixture.Run.Id && r.OwnerUserId == otherUser, TestContext.Current.CancellationToken));

            var secondData = new
            {
                AccountReconciliationRuns = new[] { fixture.Run.ToBackupDto() },
                AccountReconciliationEntries = new[] { fixture.Entry.ToBackupDto() },
                AccountReconciliationAggregateEntries = new[]
                {
                    fixture.WrongDetail.ToBackupDto(),
                    fixture.UnreadableDetail.ToBackupDto()
                }
            };
            await ImportPayloadAsync(db, importingUser, secondData, replaceExisting: true);

            var importedRun = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == importingUser, TestContext.Current.CancellationToken);
            Assert.NotEqual(fixture.Run.Id, importedRun.Id);
            var importedEntry = await db.AccountReconciliationEntries.AsNoTracking().SingleAsync(e => e.OwnerUserId == importingUser, TestContext.Current.CancellationToken);
            Assert.NotEqual(fixture.Entry.Id, importedEntry.Id);
            Assert.Equal(importedRun.Id, importedEntry.RunId);
            var importedDetails = await db.AccountReconciliationAggregateEntries.AsNoTracking().Where(d => d.OwnerUserId == importingUser).ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, importedDetails.Count);
            Assert.All(importedDetails, d => Assert.Equal(importedEntry.Id, d.EntryId));
            Assert.DoesNotContain(importedDetails, d => d.Id == fixture.WrongDetail.Id || d.Id == fixture.UnreadableDetail.Id);
        }
    }

    /// <summary>
    /// Notification keys of the integrity monitor follow the new account id. Keys whose account cannot
    /// be mapped are removed because they would otherwise produce a dead action.
    /// </summary>
    [Fact]
    public async Task Import_ShouldRemapAccountIntegrityKeys_WhenAccountIdsChange()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            var oldAccountId = Guid.NewGuid();
            var data = new
            {
                Accounts = new[]
                {
                    new Account.AccountBackupDto(oldAccountId, userId, AccountType.Giro, "Giro", null, 10m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                },
                Notifications = new[]
                {
                    new Notification.NotificationBackupDto(Guid.NewGuid(), userId, "mapped", "message", NotificationType.SystemAlert, NotificationTarget.HomePage, DateTime.UtcNow, true, false, $"account-integrity:{oldAccountId}:abc123", DateTime.UtcNow, null),
                    new Notification.NotificationBackupDto(Guid.NewGuid(), userId, "unmapped", "message", NotificationType.SystemAlert, NotificationTarget.HomePage, DateTime.UtcNow, true, false, $"account-integrity:{Guid.NewGuid()}:abc123", DateTime.UtcNow, null)
                }
            };

            await ImportPayloadAsync(db, userId, data, replaceExisting: false);

            var account = await db.Accounts.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            var mapped = await db.Notifications.AsNoTracking().SingleAsync(n => n.Title == "mapped", TestContext.Current.CancellationToken);
            Assert.Equal($"account-integrity:{account.Id}:abc123", mapped.TriggerEventKey);
            var unmapped = await db.Notifications.AsNoTracking().SingleAsync(n => n.Title == "unmapped", TestContext.Current.CancellationToken);
            Assert.Null(unmapped.TriggerEventKey);
        }
    }

    /// <summary>
    /// The versioned pre-reconciliation backup fixture is a real old version-3 backup: it has no protocol
    /// sections, remains readable, restores its accounts, neither deletes the existing protocol nor creates
    /// a second reconciliation run.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldKeepExistingProtocol_WhenFixtureBackupPredatesReconciliation()
    {
        await using var db = CreateDb(out var connection);
        await using (connection)
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "legacy-backup-user");
            var run = new AccountReconciliationRun(userId);
            run.Complete(1, 0, 0, 0);
            db.AccountReconciliationRuns.Add(run);
            var entry = new AccountReconciliationEntry(
                userId,
                run.Id,
                Guid.NewGuid(),
                "Beweiskonto",
                10m,
                null,
                12m,
                AccountReconciliationBaselineSource.Existing);
            db.AccountReconciliationEntries.Add(entry);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            marker.Complete(1);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var fixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Backups", "legacy-backup-v3-pre-reconciliation.zip");
            Assert.True(File.Exists(fixturePath), $"Legacy backup fixture missing: {fixturePath}");
            using var archive = System.IO.Compression.ZipFile.OpenRead(fixturePath);
            var zipEntry = Assert.Single(archive.Entries);
            using var zipEntryStream = zipEntry.Open();
            using var payload = new MemoryStream();
            await zipEntryStream.CopyToAsync(payload, TestContext.Current.CancellationToken);
            var payloadText = Encoding.UTF8.GetString(payload.ToArray());
            Assert.DoesNotContain("AccountReconciliationRuns", payloadText, StringComparison.Ordinal);
            Assert.DoesNotContain("AccountReconciliationEntries", payloadText, StringComparison.Ordinal);
            Assert.DoesNotContain("AccountReconciliationAggregateEntries", payloadText, StringComparison.Ordinal);
            Assert.DoesNotContain("AccountReconciliationBootstrap", payloadText, StringComparison.Ordinal);

            payload.Position = 0;
            await CreateImportService(db).ImportAsync(userId, payload, replaceExisting: true, TestContext.Current.CancellationToken);

            var persistedRun = await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(r => r.OwnerUserId == userId, TestContext.Current.CancellationToken);
            Assert.Equal(run.Id, persistedRun.Id);
            Assert.Equal(AccountReconciliationStatus.Completed, persistedRun.Status);
            Assert.Single(await db.AccountReconciliationEntries.AsNoTracking().Where(e => e.RunId == run.Id).ToListAsync(TestContext.Current.CancellationToken));
            var restored = await db.Accounts.AsNoTracking().SingleAsync(a => a.Name == "GiroLegacy", TestContext.Current.CancellationToken);
            Assert.Equal(250.75m, restored.CurrentBalance);
        }
    }

    /// <summary>
    /// Backup export contains the three user-owned protocol arrays plus the installation-wide bootstrap
    /// marker as an optional informational section. The marker remains excluded from RequiredDataProperties.
    /// </summary>
    [Fact]
    public async Task CreateAsync_ShouldExportReconciliationSections_WhenProtocolExists()
    {
        await using var db = CreateDb(out var connection);
        var temp = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString());
        try
        {
            var userId = Guid.NewGuid();
            AddUser(db, userId, "export-user");
            var fixture = CreateProtocol(userId);
            db.AccountReconciliationRuns.Add(fixture.Run);
            db.AccountReconciliationEntries.Add(fixture.Entry);
            db.AccountReconciliationAggregateEntries.AddRange(fixture.WrongDetail, fixture.UnreadableDetail);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            Directory.CreateDirectory(temp);
            var env = new TestHostEnvironment { ContentRootPath = temp };
            var service = new BackupService(db, env, NullLogger<BackupService>.Instance, new ServiceCollection().BuildServiceProvider());
            var backup = await service.CreateAsync(userId, ct: TestContext.Current.CancellationToken);
            var record = await db.Backups.SingleAsync(b => b.Id == backup.Id, TestContext.Current.CancellationToken);
            var path = Path.Combine(temp, "backups", userId.ToString("N"), record.StoragePath);
            using var fs = File.OpenRead(path);
            using var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Read);
            using var entryStream = zip.Entries[0].Open();
            using var ms = new MemoryStream();
            await entryStream.CopyToAsync(ms, TestContext.Current.CancellationToken);
            var lines = Encoding.UTF8.GetString(ms.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            using var doc = JsonDocument.Parse(lines[1]);
            var root = doc.RootElement;

            Assert.Equal(1, root.GetProperty("AccountReconciliationRuns").GetArrayLength());
            Assert.Equal(1, root.GetProperty("AccountReconciliationEntries").GetArrayLength());
            Assert.Equal(2, root.GetProperty("AccountReconciliationAggregateEntries").GetArrayLength());
            Assert.Equal(JsonValueKind.Object, root.GetProperty("AccountReconciliationBootstrap").ValueKind);
            Assert.Equal(AccountReconciliationBootstrap.SingletonId, root.GetProperty("AccountReconciliationBootstrap").GetProperty("Id").GetInt32());
        }
        finally
        {
            connection.Dispose();
            try { Directory.Delete(temp, true); } catch { }
        }
    }
}
