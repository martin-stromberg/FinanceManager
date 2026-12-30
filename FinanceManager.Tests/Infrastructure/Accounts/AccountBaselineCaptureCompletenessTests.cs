using System.Globalization;
using System.Text;
using FinanceManager.Application.Accounts;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Aggregates;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Accounts
{
    /// <summary>
    /// Regression coverage of the capture completeness contract against the productive factory wiring
    /// (review finding: the neutral capture deferral stayed invisible to the single-shot callers).
    /// Under sustained conflicting writes the aggregate rebuild and the backup restore must abort
    /// before their first mutation instead of overwriting values without durably stored evidence,
    /// the restore interruption marker must survive the incompleteness, and the retry after the write
    /// load ends must complete fully.
    /// </summary>
    public sealed class AccountBaselineCaptureCompletenessTests : IDisposable
    {
        private sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
        {
            public AppDbContext CreateDbContext()
                => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

            public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(CreateDbContext());
        }

        private sealed class ListLogger<T> : ILogger<T>
        {
            private readonly object _sync = new();
            private readonly List<string> _messages = new();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                lock (_sync)
                {
                    _messages.Add(formatter(state, exception));
                }
            }

            public bool Contains(string text)
            {
                lock (_sync)
                {
                    return _messages.Any(m => m.Contains(text, StringComparison.Ordinal));
                }
            }
        }

        private readonly string _tempDir;
        private readonly string _dbPath;
        private readonly string _connectionString;
        private readonly TestDbContextFactory _factory;

        /// <summary>
        /// Initializes a migrated file-based SQLite database per test.
        /// </summary>
        public AccountBaselineCaptureCompletenessTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-capture-completeness-tests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_tempDir);
            _dbPath = Path.Combine(_tempDir, "test.db");
            _connectionString = $"Data Source={_dbPath}";
            _factory = new TestDbContextFactory(_connectionString);
            using var db = _factory.CreateDbContext();
            db.Database.Migrate();
        }

        /// <summary>
        /// Cleans up the temporary database files.
        /// </summary>
        public void Dispose()
        {
            try
            {
                SqliteConnection.ClearAllPools();
                Directory.Delete(_tempDir, true);
            }
            catch { }
        }

        private static readonly Action<int, int> NoProgress = (_, _) => { };

        private async Task<User> AddUserAsync(string name)
        {
            using var db = _factory.CreateDbContext();
            var user = new User(name, "hash");
            db.Users.Add(user);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return user;
        }

        private async Task<Account> AddAccountAsync(Guid ownerId, string name, decimal balance)
        {
            using var db = _factory.CreateDbContext();
            var account = new Account(ownerId, AccountType.Giro, name, null, Guid.NewGuid());
            db.Accounts.Add(account);
            account.AdjustBalance(balance);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return account;
        }

        private async Task<AccountReconciliationRun> AddOpenRunAsync(Guid userId, bool restoreStarted = false)
        {
            using var db = _factory.CreateDbContext();
            var run = new AccountReconciliationRun(userId);
            db.AccountReconciliationRuns.Add(run);
            if (restoreStarted)
            {
                run.SetRestoreStarted();
            }
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return run;
        }

        private async Task SeedPostingsAsync(Guid accountId, int count, decimal amountEach)
        {
            using var db = _factory.CreateDbContext();
            var date = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var postings = new List<Posting>(count);
            for (var index = 0; index < count; index++)
            {
                postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date.AddDays(index), amountEach));
            }
            db.Postings.AddRange(postings);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        private void ExecuteSql(string sql, params (string Name, object Value)[] parameters)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = value;
                cmd.Parameters.Add(p);
            }
            cmd.ExecuteNonQuery();
        }

        private string ReadScalar(string sql)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToString(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) ?? string.Empty;
        }

        /// <summary>
        /// Alternates the raw balance text of one account in a tight loop on its own connection until
        /// signalled to stop. Every write is a committed parseable, unique balance change of the kind a
        /// concurrent booking produces, so any capture scan/write window overlapping the stream must
        /// trigger the optimistic capture guard. Unlike the capture-conflict writer the values stay
        /// parseable, so a capture that completes after the stream ends yields ordinary evidence.
        /// </summary>
        /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
        /// <param name="stop">Synchronisationsobjekt, über das die Writerschleife angehalten wird.</param>
        /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
        private Task RunParseableBalanceWriterAsync(Guid accountId, ManualResetEventSlim stop, CancellationToken ct)
        {
            return Task.Run(() =>
            {
                using var conn = new SqliteConnection(_connectionString);
                conn.Open();
                using (var pragma = conn.CreateCommand())
                {
                    // busy timeout against the capture write transactions; synchronous OFF because
                    // the writer is a load generator on a throwaway test database, not evidence
                    pragma.CommandText = "PRAGMA busy_timeout = 5000; PRAGMA synchronous = OFF;";
                    pragma.ExecuteNonQuery();
                }
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE Accounts SET CurrentBalance = $v WHERE Id = $id";
                var idParam = cmd.CreateParameter();
                idParam.ParameterName = "$id";
                idParam.Value = accountId.ToString().ToUpperInvariant();
                cmd.Parameters.Add(idParam);
                var valueParam = cmd.CreateParameter();
                valueParam.ParameterName = "$v";
                cmd.Parameters.Add(valueParam);
                var counter = 1000;
                while (!stop.Wait(1) && !ct.IsCancellationRequested)
                {
                    // a unique parseable text per write: any single intervening write proves itself
                    // at the capture guard regardless of how many writes land inside the window
                    valueParam.Value = (++counter).ToString(CultureInfo.InvariantCulture);
                    cmd.ExecuteNonQuery();
                }
            }, ct);
        }

        private void EnableWal()
        {
            ExecuteSql("PRAGMA journal_mode=WAL;");
            Assert.Equal("wal", ReadScalar("PRAGMA journal_mode;"));
        }

        /// <summary>
        /// Verifies the enforced completeness contract of the rebuild against the productive factory
        /// wiring: while a continuous write stream conflicts every capture attempt of every
        /// completeness round, the rebuild aborts with the capture-incomplete exception before
        /// deleting any aggregate or touching any balance, and the repetition after the write load
        /// ends completes fully.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldAbortBeforeAnyMutation_WhenCaptureStaysIncomplete()
        {
            var ct = TestContext.Current.CancellationToken;
            EnableWal();
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await SeedPostingsAsync(account.Id, 20000, 1.00m);
            await AddOpenRunAsync(user.Id);

            // a pre-existing wrong aggregate row proves that nothing was deleted during the abort
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2021-01-01 00:00:00', 50, '2021-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));

            // productive wiring shape: the factory baseline service injected into the rebuild
            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var baseline = new AccountReconciliationBaselineService(_factory, logger);
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunParseableBalanceWriterAsync(account.Id, stopWriter, ct);
            await Task.Delay(50, ct); // let the write stream establish before the first scan

            using (var sharedDb = _factory.CreateDbContext())
            {
                var rebuild = new PostingAggregateService(sharedDb, baseline);
                var ex = await Assert.ThrowsAsync<AccountBaselineCaptureIncompleteException>(
                    () => rebuild.RebuildForUserAsync(user.Id, NoProgress, ct));
                Assert.Equal(1, ex.MissingAccountCount);
            }
            stopWriter.Set();
            await writerTask;

            Assert.True(logger.Contains("incomplete after all capture rounds"),
                "The capture never reported incompleteness although the write stream conflicted every capture round.");

            // nothing mutated: the wrong aggregate row survived, no evidence entry appeared
            using (var db = _factory.CreateDbContext())
            {
                var aggregates = await db.PostingAggregates.ToListAsync(ct);
                Assert.Single(aggregates);
                Assert.Equal(50m, aggregates[0].Amount);
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
            }

            // retry after the write load ends: the rebuild completes fully
            using (var sharedDb = _factory.CreateDbContext())
            {
                var rebuild = new PostingAggregateService(sharedDb, baseline);
                await rebuild.RebuildForUserAsync(user.Id, NoProgress, ct);
            }
            using var db2 = _factory.CreateDbContext();
            Assert.Equal(20000m, (await db2.Accounts.SingleAsync(a => a.Id == account.Id, ct)).CurrentBalance);
            // the seeded wrong row is replaced by the rebuilt correct set (the postings span one day
            // each, so no correct monthly sum can ever reach the wrong amount of 50)
            var rebuiltAggregates = await db2.PostingAggregates.ToListAsync(ct);
            Assert.NotEmpty(rebuiltAggregates);
            Assert.DoesNotContain(rebuiltAggregates, a => a.Amount == 50m);
            Assert.Single(await db2.AccountReconciliationEntries.ToListAsync(ct));
        }

        /// <summary>
        /// Verifies the enforced completeness contract of the restore against the productive factory
        /// wiring: while a continuous write stream conflicts every capture attempt, the import aborts
        /// before clearing or importing any data — the existing accounts, postings and the unmarked
        /// run survive untouched — and the repetition after the write load ends completes fully.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task ImportAsync_ShouldAbortBeforeAnyMutation_WhenCaptureStaysIncomplete()
        {
            var ct = TestContext.Current.CancellationToken;
            EnableWal();
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await SeedPostingsAsync(account.Id, 20000, 1.00m);
            await AddOpenRunAsync(user.Id);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunParseableBalanceWriterAsync(account.Id, stopWriter, ct);
            await Task.Delay(50, ct);

            var payload = "{\"Type\":\"Backup\",\"Version\":3}\n{}";
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload)))
            {
                var ex = await Assert.ThrowsAsync<AccountBaselineCaptureIncompleteException>(
                    () => CreateImportService(user.Id, logger).ImportAsync(user.Id, stream, replaceExisting: true, ct));
                Assert.Equal(1, ex.MissingAccountCount);
            }
            stopWriter.Set();
            await writerTask;

            // no mutation at all: account and postings survived, the run carries no restore marker
            using (var db = _factory.CreateDbContext())
            {
                Assert.True(await db.Accounts.AnyAsync(a => a.Id == account.Id, ct));
                Assert.Equal(20000, await db.Postings.CountAsync(p => p.AccountId == account.Id, ct));
                var run = await db.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
                Assert.Null(run.RestoreStartedUtc);
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
            }

            // retry after the write load ends: the restore completes fully and captures the evidence
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload)))
            {
                await CreateImportService(user.Id, logger).ImportAsync(user.Id, stream, replaceExisting: true, ct);
            }
            using var db2 = _factory.CreateDbContext();
            // the replacing restore cleared the original account (the empty backup imports nothing)
            Assert.False(await db2.Accounts.AnyAsync(a => a.OwnerUserId == user.Id, ct));
            // the pre-restore evidence of the original account is durably stored and the marker cleared
            var entry = await db2.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(account.Id, entry.AccountId);
            var run2 = await db2.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
            Assert.Null(run2.RestoreStartedUtc);
        }

        /// <summary>
        /// Verifies the restore-marker semantics: while the capture of the restored accounts stays
        /// incomplete, CaptureRestoredAsync keeps the interruption marker so the continuation captures
        /// the missing accounts with the correct interrupted-restore provenance; once the capture
        /// completes, the marker is cleared.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CaptureRestoredAsync_ShouldKeepRestoreMarker_WhenCaptureStaysIncomplete()
        {
            var ct = TestContext.Current.CancellationToken;
            EnableWal();
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await SeedPostingsAsync(account.Id, 20000, 1.00m);
            await AddOpenRunAsync(user.Id, restoreStarted: true);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var svc = new AccountReconciliationBaselineService(_factory, logger);
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunParseableBalanceWriterAsync(account.Id, stopWriter, ct);
            await Task.Delay(50, ct);

            var incomplete = await svc.CaptureRestoredAsync(user.Id, ct);
            stopWriter.Set();
            await writerTask;

            Assert.Contains(account.Id, incomplete.AccountsMissingCapture);
            using (var db = _factory.CreateDbContext())
            {
                // the marker survives the incompleteness; no partial evidence exists
                var run = await db.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
                Assert.NotNull(run.RestoreStartedUtc);
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
            }

            // resumption path of the open run (the continuation enqueued at every application start):
            // EnsureCapturedAsync captures the missing account with interrupted-restore provenance
            var resumed = await svc.EnsureCapturedAsync(user.Id, ct);
            Assert.Empty(resumed.AccountsMissingCapture);
            using (var db = _factory.CreateDbContext())
            {
                var entry = await db.AccountReconciliationEntries.SingleAsync(ct);
                Assert.Equal(AccountReconciliationBaselineSource.InterruptedRestore, entry.BaselineSource);
                Assert.Equal(20000m, entry.NewBalance);
            }

            // a repeated successful restore capture (the user retries the restore) clears the marker
            var complete = await svc.CaptureRestoredAsync(user.Id, ct);
            Assert.Empty(complete.AccountsMissingCapture);
            using var db2 = _factory.CreateDbContext();
            var run2 = await db2.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
            Assert.Null(run2.RestoreStartedUtc);
        }

        /// <summary>
        /// Mutable diagnostics of the marker-activated account writer, asserted by the regression
        /// test so a silently faulting or starving writer fails with an analyzable message instead
        /// of a bare missing-abort failure.
        /// </summary>
        private sealed class WriterDiagnostics
        {
            public int WriteCount;
            public bool MarkerSeen;
            public string? Error;
        }

        /// <summary>
        /// Alternates the raw balance text of every account row in a tight loop on its own connection,
        /// but only after the restore marker appears in the run table. The marker is written strictly
        /// after the restore pre-capture completed, so this writer deterministically leaves the first
        /// import capture untouched while conflicting every capture attempt of the post-import capture.
        /// Every write is a committed parseable, unique balance change of the kind a concurrent booking
        /// produces, so any capture scan/write window overlapping the stream must trigger the guard.
        /// </summary>
        /// <param name="stop">Synchronisationsobjekt, über das die Writerschleife angehalten wird.</param>
        /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
        /// <param name="diagnostics">Optionale Ablage für Diagnoseinformationen des Writer-Prozesses.</param>
        private Task RunPostMarkerAccountWriterAsync(ManualResetEventSlim stop, CancellationToken ct, WriterDiagnostics? diagnostics = null)
        {
            return Task.Run(() =>
            {
                try
                {
                    using var conn = new SqliteConnection(_connectionString);
                    conn.Open();
                    using (var pragma = conn.CreateCommand())
                    {
                        pragma.CommandText = "PRAGMA busy_timeout = 5000; PRAGMA synchronous = OFF;";
                        pragma.ExecuteNonQuery();
                    }
                    using (var probe = conn.CreateCommand())
                    {
                        probe.CommandText = "SELECT COUNT(1) FROM AccountReconciliationRuns WHERE RestoreStartedUtc IS NOT NULL";
                        while (!stop.IsSet && !ct.IsCancellationRequested)
                        {
                            if (Convert.ToInt32(probe.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                            {
                                if (diagnostics != null) { diagnostics.MarkerSeen = true; }
                                break;
                            }
                            Thread.Sleep(5);
                        }
                    }
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "UPDATE Accounts SET CurrentBalance = $v";
                    var valueParam = cmd.CreateParameter();
                    valueParam.ParameterName = "$v";
                    cmd.Parameters.Add(valueParam);
                    var counter = 1000;
                    while (!stop.Wait(1) && !ct.IsCancellationRequested)
                    {
                        valueParam.Value = (++counter).ToString(CultureInfo.InvariantCulture);
                        cmd.ExecuteNonQuery();
                        if (diagnostics != null) { diagnostics.WriteCount++; }
                    }
                }
                catch (Exception ex)
                {
                    if (diagnostics != null) { diagnostics.Error = ex.GetType().Name + ": " + ex.Message; }
                }
            }, ct);
        }

        private static string BuildBackupPayloadWithAccount(Guid accountBackupId, string name, decimal balance, int postingCount)
        {
            var accountDto = new Account.AccountBackupDto(
                accountBackupId,
                Guid.Empty,
                AccountType.Giro,
                name,
                null,
                balance,
                Guid.Empty,
                null,
                FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.None,
                new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                null);
            var postings = new List<Posting.PostingBackupDto>(postingCount);
            for (var index = 0; index < postingCount; index++)
            {
                postings.Add(new Posting.PostingBackupDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    PostingKind.Bank,
                    accountBackupId,
                    null,
                    null,
                    null,
                    new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
                    new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
                    1.00m,
                    null,
                    "p" + index,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null));
            }
            var payload = new
            {
                Accounts = new[] { accountDto },
                Postings = postings
            };
            return "{\"Type\":\"Backup\",\"Version\":3}\n" + System.Text.Json.JsonSerializer.Serialize(payload);
        }

        /// <summary>
        /// Verifies the state-truthful abort stage of a capture-incomplete abort raised by the final
        /// rebuild that is embedded in a restore (review finding: the rebuild itself evaluates its
        /// capture invariant context-free as before-any-mutation because a standalone rebuild has not
        /// mutated anything yet, but the same abort inside an already mutating restore must surface as
        /// after-data-import). The concurrent race that makes the rebuild-internal capture incomplete
        /// right after a complete post-import capture cannot be provoked deterministically, so the
        /// rebuild is substituted at unit level by the exact exception the productive
        /// <see cref="PostingAggregateService"/> throws in that situation; the end-to-end chain of the
        /// direct post-import capture is covered by the concurrency test below. The import must then
        /// surface the after-import stage with the matching machine-readable error code, and the
        /// already imported backup data must survive as the documented interruption state.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task ImportAsync_ShouldReportAfterDataImport_WhenEmbeddedRebuildAbortsCaptureIncomplete()
        {
            var ct = TestContext.Current.CancellationToken;
            var user = await AddUserAsync("u1");
            await AddAccountAsync(user.Id, "Giro-Old", 999m);
            await AddOpenRunAsync(user.Id);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var accountBackupId = Guid.NewGuid();
            var payload = BuildBackupPayloadWithAccount(accountBackupId, "Giro-Restored", 100m, 3);

            // substitute of the embedded final rebuild: throws exactly the exception the productive
            // rebuild throws when its own capture stays incomplete — evaluated context-free as
            // before-any-mutation, because the standalone rebuild knows no outer operation state
            var aggregateMock = new Mock<FinanceManager.Application.Aggregates.IPostingAggregateService>();
            aggregateMock
                .Setup(s => s.RebuildForUserAsync(It.IsAny<Guid>(), It.IsAny<Action<int, int>>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AccountBaselineCaptureIncompleteException(user.Id, 1, AccountBaselineCaptureAbortStage.BeforeDataChanges));

            var db = _factory.CreateDbContext();
            var baseline = new AccountReconciliationBaselineService(_factory, logger);
            var importService = new SetupImportService(
                db,
                new Mock<IStatementDraftService>().Object,
                aggregateMock.Object,
                NullLogger<SetupImportService>.Instance,
                reconciliationBaselineService: baseline);

            AccountBaselineCaptureIncompleteException? ex = null;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload)))
            {
                try
                {
                    await importService.ImportAsync(user.Id, stream, replaceExisting: true, ct);
                }
                catch (AccountBaselineCaptureIncompleteException captured)
                {
                    ex = captured;
                }
            }

            // the restore operation corrects the context-blind stage of the embedded rebuild:
            // the backup data is already applied, so the abort is after the data import
            Assert.NotNull(ex);
            Assert.Equal(AccountBaselineCaptureAbortStage.AfterDataImport, ex!.AbortStage);
            Assert.Equal("Err_Backup_RestoreInterruptedAfterImport", ex.RestoreErrorCode);
            Assert.DoesNotContain("No data was changed", ex.Message, StringComparison.Ordinal);

            // the context wrap must preserve the original rebuild exception as the inner exception:
            // it carries the actual inner throw site of the rebuild for the operational diagnosis
            var inner = Assert.IsType<AccountBaselineCaptureIncompleteException>(ex.InnerException);
            Assert.Equal(AccountBaselineCaptureAbortStage.BeforeDataChanges, inner.AbortStage);
            Assert.Equal(user.Id, inner.UserId);
            Assert.Equal(ex.UserId, inner.UserId);
            Assert.Equal(ex.MissingAccountCount, inner.MissingAccountCount);

            // the already applied backup data survives as the documented interruption state
            using var check = _factory.CreateDbContext();
            var imported = await check.Accounts.SingleOrDefaultAsync(a => a.OwnerUserId == user.Id, ct);
            Assert.NotNull(imported);
            Assert.Equal("Giro-Restored", imported!.Name);
        }

        /// <summary>
        /// Verifies the second capture abort chain of the restore end-to-end (review finding: exactly
        /// this state-bearing chain was untested): the pre-capture succeeds, the restore marker is set,
        /// the existing data is replaced and the backup data imported — and only the post-import capture
        /// stays incomplete because the marker-activated write stream conflicts every capture round.
        /// The import then aborts before the final rebuild with the after-import stage of the
        /// capture-incomplete exception: the imported account survives as the documented interruption
        /// state, no aggregates are built, the restore marker stays set for the continuation, and the
        /// technical message does not claim that no data was changed. After the write load ends the
        /// continuation captures the imported account with interrupted-restore provenance and the
        /// repeated restore completes fully.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task ImportAsync_ShouldAbortBeforeFinalRebuild_WhenRestoredCaptureStaysIncomplete()
        {
            var ct = TestContext.Current.CancellationToken;
            EnableWal();
            var user = await AddUserAsync("u1");
            await AddAccountAsync(user.Id, "Giro-Old", 999m);
            await AddOpenRunAsync(user.Id);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var diagnostics = new WriterDiagnostics();
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunPostMarkerAccountWriterAsync(stopWriter, ct, diagnostics);

            var accountBackupId = Guid.NewGuid();
            // the posting count widens the capture scan window far beyond the write cadence of the
            // uncontended writer, exactly like the rebuild regression test: a scan of a few rows
            // would slip through the millisecond gaps between the writes
            var payload = BuildBackupPayloadWithAccount(accountBackupId, "Giro-Restored", 20000m, 20000);
            AccountBaselineCaptureIncompleteException? ex = null;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload)))
            {
                try
                {
                    await CreateImportService(user.Id, logger).ImportAsync(user.Id, stream, replaceExisting: true, ct);
                }
                catch (AccountBaselineCaptureIncompleteException captured)
                {
                    ex = captured;
                }
            }
            stopWriter.Set();
            await writerTask;
            Assert.True(diagnostics.MarkerSeen, "The writer never saw the restore marker; error: " + (diagnostics.Error ?? "none"));
            Assert.True(diagnostics.WriteCount > 0, "The writer never wrote; error: " + (diagnostics.Error ?? "none"));
            Assert.True(ex != null, $"No capture-incomplete abort. writes={diagnostics.WriteCount} error={diagnostics.Error ?? "none"}");

            // the abort carries the after-import stage machine-readably: the backup data is already
            // applied and only the final rebuild is outstanding — the technical message must not
            // claim that no data was changed, because the restore mutations already ran
            Assert.Equal(AccountBaselineCaptureAbortStage.AfterDataImport, ex!.AbortStage);
            Assert.Equal("Err_Backup_RestoreInterruptedAfterImport", ex.RestoreErrorCode);
            Assert.DoesNotContain("No data was changed", ex.Message, StringComparison.Ordinal);

            using (var db = _factory.CreateDbContext())
            {
                // the imported account and its postings survive as the documented interruption state
                var imported = await db.Accounts.SingleOrDefaultAsync(a => a.OwnerUserId == user.Id, ct);
                Assert.NotNull(imported);
                Assert.Equal("Giro-Restored", imported!.Name);
                Assert.Equal(20000, await db.Postings.CountAsync(ct));
                // the final rebuild never ran: no aggregate rows exist
                Assert.Empty(await db.PostingAggregates.ToListAsync(ct));
                // the interruption marker survives on the open run so the continuation captures the
                // missing account with the correct provenance. The pre-capture evidence of the
                // replaced pre-restore account is a correct part of the protocol, but the restored
                // account itself has no entry yet: exactly its capture stayed incomplete.
                var run = await db.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
                Assert.NotNull(run.RestoreStartedUtc);
                var entries = await db.AccountReconciliationEntries.ToListAsync(ct);
                Assert.DoesNotContain(entries, e => e.AccountId == imported.Id);
            }

            // resumption path of the open run (re-enqueued after the restore and at every start):
            // the missing account is captured with interrupted-restore provenance
            var svc = new AccountReconciliationBaselineService(_factory, logger);
            var resumed = await svc.EnsureCapturedAsync(user.Id, ct);
            Assert.Empty(resumed.AccountsMissingCapture);
            using (var db = _factory.CreateDbContext())
            {
                var imported = await db.Accounts.SingleAsync(a => a.OwnerUserId == user.Id, ct);
                var entry = await db.AccountReconciliationEntries.SingleAsync(e => e.AccountId == imported.Id, ct);
                Assert.Equal(AccountReconciliationBaselineSource.InterruptedRestore, entry.BaselineSource);
            }

            // retry after the write load ends: the restore completes fully, builds the aggregates
            // and clears the marker through the successful post-import capture
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload)))
            {
                await CreateImportService(user.Id, logger).ImportAsync(user.Id, stream, replaceExisting: true, ct);
            }
            using var db2 = _factory.CreateDbContext();
            Assert.NotEmpty(await db2.PostingAggregates.ToListAsync(ct));
            var run2 = await db2.AccountReconciliationRuns.SingleAsync(r => r.OwnerUserId == user.Id, ct);
            Assert.Null(run2.RestoreStartedUtc);
        }

        /// <summary>
        /// Creates the import service in the productive wiring shape: a long-lived caller context for
        /// the import mutations and the factory baseline capture service resolved from injection.
        /// </summary>
        /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
        /// <param name="logger">Test-Logger zur Auswertung der Capture-Meldungen.</param>
        /// <returns>Den produktiv verdrahteten Import-Service für den Testfall.</returns>
        private SetupImportService CreateImportService(Guid userId, ListLogger<AccountReconciliationBaselineService> logger)
        {
            var db = _factory.CreateDbContext();
            var baseline = new AccountReconciliationBaselineService(_factory, logger);
            var aggregateService = new PostingAggregateService(db, baseline);
            var statementDraftMock = new Mock<IStatementDraftService>();
            return new SetupImportService(
                db,
                statementDraftMock.Object,
                aggregateService,
                NullLogger<SetupImportService>.Instance,
                reconciliationBaselineService: baseline);
        }
    }
}
