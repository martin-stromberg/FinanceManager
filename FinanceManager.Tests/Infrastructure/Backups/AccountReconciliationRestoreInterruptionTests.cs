using System.IO.Compression;
using System.Text;
using System.Text.Json;
using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Backups;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Backups;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Backups;

/// <summary>
/// Covers restore interruptions of the one-time account reconciliation: partially imported accounts
/// keep the balance already stored by the backup, missing protocol entries are completed later, a
/// restore without durable evidence changes nothing, and the productive restore path uses the shared
/// maintenance gate and re-enqueues open runs after success, failure and cancellation.
/// </summary>
public sealed class AccountReconciliationRestoreInterruptionTests
{
    private static readonly string[] RequiredDataProperties =
    [
        "Accounts",
        "Contacts",
        "ContactCategories",
        "AliasNames",
        "SavingsPlanCategories",
        "SavingsPlans",
        "SecurityCategories",
        "Securities",
        "SecurityPrices",
        "StatementImports",
        "StatementEntries",
        "Postings",
        "StatementDrafts",
        "StatementDraftEntries",
        "ReportFavorites",
        "HomeKpis",
        "AttachmentCategories",
        "Attachments",
        "Notifications",
        "AccountShares",
        "BudgetCategories",
        "BudgetPurposes",
        "BudgetRules",
        "BudgetOverrides"
    ];

    private sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext()
            => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "FinanceManager.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private sealed class RestoreHarness : IDisposable
    {
        public RestoreHarness()
        {
            TempDir = Path.Combine(Path.GetTempPath(), "fm-restore-interruption-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(TempDir);
            DatabasePath = Path.Combine(TempDir, "test.db");
            ConnectionString = $"Data Source={DatabasePath};Default Timeout=30";
            Factory = new TestDbContextFactory(ConnectionString);
            using (var migrateDb = Factory.CreateDbContext())
            {
                migrateDb.Database.Migrate();
            }

            TaskManager = new Mock<IBackgroundTaskManager>();
            TaskManager
                .Setup(t => t.Enqueue(It.IsAny<BackgroundTaskType>(), It.IsAny<Guid>(), It.IsAny<object?>(), It.IsAny<bool>()))
                .Returns((BackgroundTaskType type, Guid userId, object? payload, bool allowDuplicate) =>
                    new BackgroundTaskInfo(Guid.NewGuid(), type, userId, DateTime.UtcNow, BackgroundTaskStatus.Queued,
                        null, null, null, 0, 0, null, null, null, null, null, null, null));

            AggregateService = new Mock<IPostingAggregateService>();
            AggregateService
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            StatementDraftService = new Mock<IStatementDraftService>();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(ConnectionString));
            services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(ConnectionString), ServiceLifetime.Scoped);
            services.AddSingleton(TaskManager.Object);
            services.AddSingleton(AggregateService.Object);
            services.AddSingleton(StatementDraftService.Object);
            services.AddReconciliationTestServices();
            Provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

            OuterDb = Factory.CreateDbContext();
            var env = new TestHostEnvironment { ContentRootPath = TempDir };
            BackupService = new BackupService(OuterDb, env, NullLogger<BackupService>.Instance, Provider);
        }

        public string TempDir { get; }
        public string DatabasePath { get; }
        public string ConnectionString { get; }
        public TestDbContextFactory Factory { get; }
        public ServiceProvider Provider { get; }
        public AppDbContext OuterDb { get; }
        public BackupService BackupService { get; }
        public Mock<IBackgroundTaskManager> TaskManager { get; }
        public Mock<IPostingAggregateService> AggregateService { get; }
        public Mock<IStatementDraftService> StatementDraftService { get; }

        public void ExecuteSql(string sql)
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        public void Dispose()
        {
            OuterDb.Dispose();
            Provider.Dispose();
            try
            {
                SqliteConnection.ClearPool(new SqliteConnection(ConnectionString));
                foreach (var path in new[] { DatabasePath, DatabasePath + "-wal", DatabasePath + "-shm" })
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                Directory.Delete(TempDir, true);
            }
            catch
            {
                // Test cleanup must not hide the actual test result.
            }
        }
    }

    private static async Task<User> AddUserAsync(AppDbContext db, string name)
    {
        var user = new User(name, "test-password-hash") { Id = Guid.NewGuid() };
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return user;
    }

    private static Account AddAccount(AppDbContext db, Guid ownerUserId, string name, decimal balance)
    {
        var account = new Account(ownerUserId, AccountType.Giro, name, null, Guid.NewGuid());
        account.AdjustBalance(balance);
        db.Accounts.Add(account);
        return account;
    }

    private static async Task<BackupRecord> AddBackupZipAsync(RestoreHarness harness, Guid userId, IReadOnlyDictionary<string, object> sections)
    {
        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var property in RequiredDataProperties)
        {
            data[property] = Array.Empty<object>();
        }
        foreach (var (key, value) in sections)
        {
            data[key] = value;
        }

        var payload = JsonSerializer.Serialize(new { Type = "Backup", Version = 3 }) + "\n" + JsonSerializer.Serialize(data);
        var fileName = $"backup-test-{Guid.NewGuid():N}.zip";
        var userDirectory = Path.Combine(harness.TempDir, "backups", userId.ToString("N"));
        Directory.CreateDirectory(userDirectory);
        var path = Path.Combine(userDirectory, fileName);
        await using (var fileStream = File.Create(path))
        using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create, leaveOpen: false))
        {
            var entry = archive.CreateEntry("backup-test.ndjson", CompressionLevel.NoCompression);
            await using var entryStream = entry.Open();
            var bytes = Encoding.UTF8.GetBytes(payload);
            await entryStream.WriteAsync(bytes, TestContext.Current.CancellationToken);
        }

        var record = new BackupRecord
        {
            OwnerUserId = userId,
            CreatedUtc = DateTime.UtcNow,
            FileName = fileName,
            SizeBytes = new FileInfo(path).Length,
            Source = "System",
            StoragePath = fileName
        };
        harness.OuterDb.Backups.Add(record);
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);
        return record;
    }

    private static Dictionary<string, object> CreateRestoreSections(Guid userId, Guid firstAccountId, Guid secondAccountId, bool includePosting)
    {
        var created = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var sections = new Dictionary<string, object>
        {
            ["Accounts"] = new[]
            {
                new Account.AccountBackupDto(firstAccountId, userId, AccountType.Giro, "Restorekonto A", null, 111.25m, Guid.NewGuid(), null, SavingsPlanExpectation.None, created, null),
                new Account.AccountBackupDto(secondAccountId, userId, AccountType.Giro, "Restorekonto B", null, 222.50m, Guid.NewGuid(), null, SavingsPlanExpectation.None, created, null)
            }
        };
        if (includePosting)
        {
            var bookingDate = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            sections["Postings"] = new[]
            {
                new Posting.PostingBackupDto(
                    Guid.NewGuid(), Guid.NewGuid(), PostingKind.Bank, firstAccountId, null, null, null,
                    bookingDate, bookingDate, 111.25m, null, "Backupbuchung", null, null, null, null,
                    null, null, null, null, null, null, null, false)
            };
        }
        return sections;
    }

    private static async Task<int> CountAccountsWithoutEntryAsync(RestoreHarness harness, Guid userId, Guid runId)
    {
        await using var db = harness.Factory.CreateDbContext();
        var accountIds = await db.Accounts.AsNoTracking().Where(a => a.OwnerUserId == userId).Select(a => a.Id).ToListAsync(TestContext.Current.CancellationToken);
        var entryAccountIds = (await db.AccountReconciliationEntries.AsNoTracking().Where(e => e.RunId == runId).Select(e => e.AccountId).ToListAsync(TestContext.Current.CancellationToken)).ToHashSet();
        return accountIds.Count(id => !entryAccountIds.Contains(id));
    }

    /// <summary>
    /// Import failures at the three overwrite points leave the run open, re-enqueue it without a restart,
    /// and lose no account: the follow-up capture documents every partially restored account. After the
    /// cause is removed, the same restore succeeds and the final restored capture covers both accounts.
    /// </summary>
    /// <param name="failurePoint">Benannter Importpunkt, an dem der Fehler ausgelöst wird.</param>
    [Theory]
    [InlineData("accounts")]
    [InlineData("postings")]
    [InlineData("rebuild")]
    public async Task Restore_ShouldCaptureRemainingAccounts_WhenImportFails(string failurePoint)
    {
        using var harness = new RestoreHarness();
        var user = await AddUserAsync(harness.OuterDb, $"restore-{failurePoint}");
        var run = new AccountReconciliationRun(user.Id);
        harness.OuterDb.AccountReconciliationRuns.Add(run);
        var originalAccount = AddAccount(harness.OuterDb, user.Id, "Altbestand", 999.99m);
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        var firstBackupAccountId = Guid.NewGuid();
        var secondBackupAccountId = Guid.NewGuid();
        var backup = await AddBackupZipAsync(harness, user.Id, CreateRestoreSections(user.Id, firstBackupAccountId, secondBackupAccountId, includePosting: true));

        var failRebuildOnce = true;
        switch (failurePoint)
        {
            case "accounts":
                harness.ExecuteSql(@"
CREATE TRIGGER fail_second_account_insert AFTER INSERT ON Accounts
WHEN (SELECT COUNT(*) FROM Accounts) >= 2
BEGIN
    SELECT RAISE(ABORT, 'test abort second account');
END;");
                break;
            case "postings":
                harness.ExecuteSql(@"
CREATE TRIGGER fail_posting_insert AFTER INSERT ON Postings
BEGIN
    SELECT RAISE(ABORT, 'test abort posting');
END;");
                break;
            case "rebuild":
                harness.AggregateService.Reset();
                harness.AggregateService
                    .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                    .Returns(() => failRebuildOnce
                        ? Task.FromException(new InvalidOperationException("test abort rebuild"))
                        : Task.CompletedTask);
                break;
        }

        var firstResult = await harness.BackupService.ApplyAsync(
            user.Id,
            backup.Id,
            backup.FileName,
            confirmationAlreadyValidated: false,
            static (_, _, _, _, _) => { },
            TestContext.Current.CancellationToken);

        Assert.Equal(BackupApplyStatus.ImportFailed, firstResult.Status);
        harness.TaskManager.Verify(
            t => t.Enqueue(BackgroundTaskType.AccountReconciliation, user.Id, null, false),
            Times.Once);

        var persistedRun = await harness.Factory.CreateDbContext().AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
        Assert.NotEqual(AccountReconciliationStatus.Completed, persistedRun.Status);

        var baseline = new AccountReconciliationBaselineService(harness.Factory, NullLogger<AccountReconciliationBaselineService>.Instance);
        await baseline.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);
        Assert.Equal(0, await CountAccountsWithoutEntryAsync(harness, user.Id, run.Id));

        await using (var checkDb = harness.Factory.CreateDbContext())
        {
            var currentAccounts = await checkDb.Accounts.AsNoTracking().Where(a => a.OwnerUserId == user.Id).ToListAsync(TestContext.Current.CancellationToken);
            var entries = await checkDb.AccountReconciliationEntries.AsNoTracking().Where(e => e.RunId == run.Id).ToListAsync(TestContext.Current.CancellationToken);
            Assert.NotEmpty(currentAccounts);
            Assert.Contains(entries, e => e.AccountId == originalAccount.Id && e.BaselineSource == AccountReconciliationBaselineSource.Existing && e.PreviousBalance == 999.99m);
            if (failurePoint is "accounts" or "postings")
            {
                Assert.Contains(entries, e => currentAccounts.Select(a => a.Id).Contains(e.AccountId) && e.BaselineSource == AccountReconciliationBaselineSource.InterruptedRestore);
                Assert.All(entries.Where(e => currentAccounts.Select(a => a.Id).Contains(e.AccountId)), e => Assert.NotEqual(0m, e.PreviousBalance));
            }
            else
            {
                Assert.Contains(entries, e => currentAccounts.Select(a => a.Id).Contains(e.AccountId) && e.BaselineSource == AccountReconciliationBaselineSource.Restored);
            }
        }

        if (failurePoint == "accounts")
        {
            harness.ExecuteSql("DROP TRIGGER fail_second_account_insert");
        }
        else if (failurePoint == "postings")
        {
            harness.ExecuteSql("DROP TRIGGER fail_posting_insert");
        }
        else
        {
            failRebuildOnce = false;
        }

        var secondResult = await harness.BackupService.ApplyAsync(
            user.Id,
            backup.Id,
            backup.FileName,
            confirmationAlreadyValidated: false,
            static (_, _, _, _, _) => { },
            TestContext.Current.CancellationToken);

        Assert.Equal(BackupApplyStatus.Succeeded, secondResult.Status);
        harness.TaskManager.Verify(
            t => t.Enqueue(BackgroundTaskType.AccountReconciliation, user.Id, null, false),
            Times.Exactly(2));
        await using (var finalDb = harness.Factory.CreateDbContext())
        {
            var finalAccounts = await finalDb.Accounts.AsNoTracking().Where(a => a.OwnerUserId == user.Id).ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, finalAccounts.Count);
            Assert.Equal(new[] { 111.25m, 222.50m }, finalAccounts.Select(a => a.CurrentBalance).OrderBy(v => v).ToArray());
            var finalEntries = await finalDb.AccountReconciliationEntries.AsNoTracking().Where(e => e.RunId == run.Id).ToListAsync(TestContext.Current.CancellationToken);
            Assert.All(finalAccounts, account => Assert.Contains(finalEntries, e => e.AccountId == account.Id && e.BaselineSource == AccountReconciliationBaselineSource.Restored));
        }
    }

    /// <summary>
    /// The manufactured process-end state (restore marker set, one partially imported account without a
    /// protocol entry) is resumed by a later capture in a new context. The interrupted-restore entry uses
    /// the balance already restored from the backup, never a misleading zero.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldResumeCapture_WhenProcessEndedDuringImport()
    {
        using var harness = new RestoreHarness();
        var user = await AddUserAsync(harness.OuterDb, "process-ended-restore");
        var run = new AccountReconciliationRun(user.Id);
        harness.OuterDb.AccountReconciliationRuns.Add(run);
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        var removedAccountId = Guid.NewGuid();
        var oldEntry = new AccountReconciliationEntry(
            user.Id,
            run.Id,
            removedAccountId,
            "Gelöschtes AltKonto",
            999.99m,
            null,
            250.75m,
            AccountReconciliationBaselineSource.Existing);
        harness.OuterDb.AccountReconciliationEntries.Add(oldEntry);
        var partialAccount = AddAccount(harness.OuterDb, user.Id, "Teilweise wiederhergestellt", 333.33m);
        run.SetRestoreStarted();
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Simulate the restart path: neither context nor tracked entities survive the process end.
        var baseline = new AccountReconciliationBaselineService(harness.Factory, NullLogger<AccountReconciliationBaselineService>.Instance);
        await baseline.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

        await using var checkDb = harness.Factory.CreateDbContext();
        var entries = await checkDb.AccountReconciliationEntries.AsNoTracking().Where(e => e.RunId == run.Id).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Contains(entries, e => e.AccountId == removedAccountId
            && e.BaselineSource == AccountReconciliationBaselineSource.Existing
            && e.PreviousBalance == 999.99m
            && e.NewBalance == 250.75m);
        Assert.Contains(entries, e => e.AccountId == partialAccount.Id
            && e.BaselineSource == AccountReconciliationBaselineSource.InterruptedRestore
            && e.PreviousBalance == 333.33m
            && e.PreviousBalance != 0m);
    }

    /// <summary>
    /// When no protocol evidence can be stored, the restore aborts before the marker and before deletion:
    /// the financial data remain byte-for-byte unchanged. After the cause disappears, the same restore is
    /// repeatable and succeeds.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldChangeNothing_WhenEvidenceCannotBeStored()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (connection)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            await using var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            var user = await AddUserAsync(db, "missing-evidence");
            var run = new AccountReconciliationRun(user.Id);
            db.AccountReconciliationRuns.Add(run);
            var account = AddAccount(db, user.Id, "Unverändert", 456.78m);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            var failingBaseline = new Mock<IAccountReconciliationBaselineService>();
            failingBaseline
                .Setup(b => b.EnsureCapturedAsync(user.Id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("protocol store unavailable"));
            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var importData = new
            {
                Accounts = new[]
                {
                    new Account.AccountBackupDto(Guid.NewGuid(), user.Id, AccountType.Giro, "Neu", null, 10m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(importData);

            async Task ImportWithAsync(IAccountReconciliationBaselineService baseline)
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
                var import = new global::SetupImportService(
                    db,
                    new Mock<IStatementDraftService>().Object,
                    aggregateMock.Object,
                    NullLogger<global::SetupImportService>.Instance,
                    reconciliationBaselineService: baseline);
                await import.ImportAsync(user.Id, stream, replaceExisting: true, TestContext.Current.CancellationToken);
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => ImportWithAsync(failingBaseline.Object));

            db.ChangeTracker.Clear();
            var unchanged = await db.Accounts.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(account.Id, unchanged.Id);
            Assert.Equal(456.78m, unchanged.CurrentBalance);
            Assert.Null((await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken)).RestoreStartedUtc);
            Assert.Empty(await db.AccountReconciliationEntries.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));

            var realBaseline = new AccountReconciliationBaselineService(db, NullLogger<AccountReconciliationBaselineService>.Instance);
            await ImportWithAsync(realBaseline);

            db.ChangeTracker.Clear();
            Assert.DoesNotContain(await db.Accounts.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken), a => a.Id == account.Id);
            Assert.Contains(await db.AccountReconciliationEntries.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken), e => e.AccountId == account.Id && e.PreviousBalance == 456.78m);
        }
    }

    /// <summary>
    /// An unreadable account balance is preserved as raw evidence instead of becoming zero; the restore
    /// may continue because this is the documented E2 case rather than missing evidence.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldProceed_WhenUnreadableEvidenceIsStored()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (connection)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            await using var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            var user = await AddUserAsync(db, "unreadable-evidence");
            var run = new AccountReconciliationRun(user.Id);
            db.AccountReconciliationRuns.Add(run);
            var account = AddAccount(db, user.Id, "Defekter Saldo", 1m);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            await db.Database.ExecuteSqlRawAsync("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = {0}", account.Id.ToString().ToUpperInvariant());

            var aggregateMock = new Mock<IPostingAggregateService>();
            aggregateMock
                .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var baseline = new AccountReconciliationBaselineService(db, NullLogger<AccountReconciliationBaselineService>.Instance);
            var importData = new
            {
                Accounts = new[]
                {
                    new Account.AccountBackupDto(Guid.NewGuid(), user.Id, AccountType.Giro, "Neu", null, 10m, Guid.NewGuid(), null, SavingsPlanExpectation.None, DateTime.UtcNow, null)
                }
            };
            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n" + JsonSerializer.Serialize(importData);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
            var import = new global::SetupImportService(
                db,
                new Mock<IStatementDraftService>().Object,
                aggregateMock.Object,
                NullLogger<global::SetupImportService>.Instance,
                reconciliationBaselineService: baseline);

            await import.ImportAsync(user.Id, stream, replaceExisting: true, TestContext.Current.CancellationToken);

            var evidence = await db.AccountReconciliationEntries.AsNoTracking().SingleAsync(e => e.AccountId == account.Id, TestContext.Current.CancellationToken);
            Assert.Null(evidence.PreviousBalance);
            Assert.Equal("unlesbar", evidence.PreviousBalanceRaw);
            Assert.NotEqual(0m, evidence.PreviousBalance ?? 1m);
        }
    }

    /// <summary>
    /// BackupService passes the process-wide gate into the importer: while the same singleton is occupied,
    /// the restore is only a waiter (active count two) and does not start. After release it succeeds and
    /// the still-open reconciliation run is re-enqueued.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_ShouldUseSharedGateAndReenqueue_WhenRestoreSucceeds()
    {
        using var harness = new RestoreHarness();
        var user = await AddUserAsync(harness.OuterDb, "shared-gate-restore");
        var run = new AccountReconciliationRun(user.Id);
        harness.OuterDb.AccountReconciliationRuns.Add(run);
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);
        var backup = await AddBackupZipAsync(harness, user.Id, CreateRestoreSections(user.Id, Guid.NewGuid(), Guid.NewGuid(), includePosting: true));
        var gate = harness.Provider.GetRequiredService<IUserMaintenanceGate>();

        await using var lease = await gate.AcquireAsync(user.Id, TestContext.Current.CancellationToken);
        var applyTask = harness.BackupService.ApplyAsync(
            user.Id,
            backup.Id,
            backup.FileName,
            confirmationAlreadyValidated: false,
            static (_, _, _, _, _) => { },
            TestContext.Current.CancellationToken);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (gate.GetActiveOperationCount(user.Id) < 2 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
        Assert.Equal(2, gate.GetActiveOperationCount(user.Id));
        Assert.False(applyTask.IsCompleted);

        await lease.DisposeAsync();
        var result = await applyTask;
        Assert.Equal(BackupApplyStatus.Succeeded, result.Status);
        harness.TaskManager.Verify(t => t.Enqueue(BackgroundTaskType.AccountReconciliation, user.Id, null, false), Times.Once);
    }

    /// <summary>
    /// Cancellation during the final rebuild propagates as cancellation, but the finally path still
    /// re-enqueues the open run without using the already-cancelled request token.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_ShouldReenqueueOpenRun_WhenRestoreIsCancelled()
    {
        using var harness = new RestoreHarness();
        var user = await AddUserAsync(harness.OuterDb, "cancelled-restore");
        var run = new AccountReconciliationRun(user.Id);
        harness.OuterDb.AccountReconciliationRuns.Add(run);
        await harness.OuterDb.SaveChangesAsync(TestContext.Current.CancellationToken);
        var backup = await AddBackupZipAsync(harness, user.Id, CreateRestoreSections(user.Id, Guid.NewGuid(), Guid.NewGuid(), includePosting: true));
        using var cancellation = new CancellationTokenSource();
        harness.AggregateService.Reset();
        harness.AggregateService
            .Setup(x => x.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
            .Returns((Guid _, Action<int, int> _, CancellationToken token) =>
            {
                cancellation.Cancel();
                return Task.FromCanceled(token);
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.BackupService.ApplyAsync(
            user.Id,
            backup.Id,
            backup.FileName,
            confirmationAlreadyValidated: false,
            static (_, _, _, _, _) => { },
            cancellation.Token));

        harness.TaskManager.Verify(t => t.Enqueue(BackgroundTaskType.AccountReconciliation, user.Id, null, false), Times.Once);
    }
}
