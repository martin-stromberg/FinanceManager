using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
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
    /// Covers <see cref="AccountReconciliationBaselineService"/> against real file-based SQLite:
    /// the atomic bootstrap, the per-account capture of immutable baseline values including the
    /// evidence of unreadable values, and the exactly-once resolution of a missing target.
    /// </summary>
    public sealed class AccountReconciliationBaselineServiceTests : IDisposable
    {
        private sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
        {
            public AppDbContext CreateDbContext()
                => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

            public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(CreateDbContext());
        }

        private readonly string _tempDir;
        private readonly string _dbPath;
        private readonly string _connectionString;
        private readonly TestDbContextFactory _factory;

        /// <summary>
        /// Initializes a migrated file-based SQLite database per test.
        /// </summary>
        public AccountReconciliationBaselineServiceTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-baseline-tests", Guid.NewGuid().ToString());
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

        private AccountReconciliationBaselineService CreateService()
            => new(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);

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

        private async Task AddBankPostingAsync(Guid accountId, decimal amount, DateTime date)
        {
            using var db = _factory.CreateDbContext();
            var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, amount);
            db.Postings.Add(posting);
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

        /// <summary>
        /// Verifies that the bootstrap creates exactly one pending run per user inside one transaction
        /// and completes the marker.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureBootstrapAsync_ShouldCreateOneRunPerUser_WhenMarkerIsOpen()
        {
            var user1 = await AddUserAsync("u1");
            var user2 = await AddUserAsync("u2");
            var svc = CreateService();

            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);

            using var db = _factory.CreateDbContext();
            var runs = await db.AccountReconciliationRuns.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, runs.Count);
            Assert.Contains(runs, r => r.OwnerUserId == user1.Id && r.Status == AccountReconciliationStatus.Pending);
            Assert.Contains(runs, r => r.OwnerUserId == user2.Id && r.Status == AccountReconciliationStatus.Pending);
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(marker.CompletedUtc);
            Assert.Equal(2, marker.RunCount);
        }

        /// <summary>
        /// Verifies idempotency: a second bootstrap changes nothing, and users created after the
        /// completed bootstrap never receive a run.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureBootstrapAsync_ShouldIgnoreNewUsers_WhenMarkerIsCompleted()
        {
            await AddUserAsync("u1");
            var svc = CreateService();
            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);

            var lateUser = await AddUserAsync("late");
            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);

            using var db = _factory.CreateDbContext();
            var runs = await db.AccountReconciliationRuns.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Single(runs);
            Assert.DoesNotContain(runs, r => r.OwnerUserId == lateUser.Id);
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(1, marker.RunCount);
        }

        /// <summary>
        /// Verifies that a database without users completes the bootstrap with zero runs.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureBootstrapAsync_ShouldComplete_WhenDatabaseHasNoUsers()
        {
            var svc = CreateService();
            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);
            using var db = _factory.CreateDbContext();
            var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(marker.CompletedUtc);
            Assert.Equal(0, marker.RunCount);
        }

        /// <summary>
        /// Verifies that the capture stores the exact balance, the target from the postings and only
        /// the diverging aggregate rows as details; consistent rows are not copied.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldStoreBalanceAndDivergingAggregates_WhenDataDiverges()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            // one wrong aggregate row: says 50 instead of 100 for booking month
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, $ps, 50, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()), ("$ps", "2025-01-01 00:00:00"));

            var svc = CreateService();
            var result = await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            Assert.Empty(result.AccountsWithUnreadableBalance);
            Assert.Empty(result.AccountsWithoutTarget);
            using var db = _factory.CreateDbContext();
            var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(999m, entry.PreviousBalance);
            Assert.Equal(100m, entry.NewBalance);
            Assert.Equal(-899m, entry.Difference);
            Assert.Equal("Giro", entry.AccountName);
            Assert.Equal(AccountReconciliationBaselineSource.Existing, entry.BaselineSource);
            Assert.Equal(AccountReconciliationEntryStatus.Captured, entry.Status);
            Assert.Equal(1, entry.WrongAggregateCount);
            // missing: the other 7 combinations (4 periods x 2 date kinds minus the existing wrong one)
            Assert.Equal(7, entry.MissingAggregateCount);
            Assert.Equal(0, entry.SurplusAggregateCount);

            var details = await db.AccountReconciliationAggregateEntries.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(8, details.Count);
            Assert.Contains(details, d => d.Kind == AggregateDeviationKind.WrongAmount && d.PreviousAmount == 50m && d.NewAmount == 100m);
            Assert.Equal(7, details.Count(d => d.Kind == AggregateDeviationKind.Missing));
        }

        /// <summary>
        /// Verifies that a repeated capture does not change the stored baseline and that an account
        /// created later is added while the run is still open.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldKeepExistingBaselineAndAddMissingAccounts_WhenCalledAgain()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            var svc = CreateService();
            await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            // change the balance after the capture, then capture again with a second account present
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 500 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            var account2 = await AddAccountAsync(user.Id, "Zweit", 0m);
            await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            using var db = _factory.CreateDbContext();
            var entries = await db.AccountReconciliationEntries.OrderBy(e => e.AccountName).ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, entries.Count);
            var first = entries.Single(e => e.AccountId == account.Id);
            Assert.Equal(999m, first.PreviousBalance);
            var second = entries.Single(e => e.AccountId == account2.Id);
            Assert.Equal(0m, second.PreviousBalance);
            Assert.Equal(0m, second.NewBalance);
            Assert.Equal(0m, second.Difference);
        }

        /// <summary>
        /// Verifies that accounts captured while the restore interruption marker is set are marked
        /// as interrupted restore and their aggregate deviations are not itemized.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldMarkInterruptedRestore_WhenRestoreFlagIsSet()
        {
            var user = await AddUserAsync("u1");
            var svc = CreateService();
            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);
            using (var db = _factory.CreateDbContext())
            {
                var run = await db.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
                run.SetRestoreStarted();
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var account = await AddAccountAsync(user.Id, "Giro", 42m);
            await AddBankPostingAsync(account.Id, 42m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            using var db2 = _factory.CreateDbContext();
            var entry = await db2.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationBaselineSource.InterruptedRestore, entry.BaselineSource);
            Assert.Equal(0, entry.MissingAggregateCount);
            Assert.Empty(await db2.AccountReconciliationAggregateEntries.ToListAsync(TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// Verifies that a corrupt account balance is stored as unreadable evidence with the raw text,
        /// never as zero.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldStoreUnreadableEvidence_WhenBalanceIsCorrupt()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var result = await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            Assert.Contains(account.Id, result.AccountsWithUnreadableBalance);
            using var db = _factory.CreateDbContext();
            var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Null(entry.PreviousBalance);
            Assert.Equal("unlesbar", entry.PreviousBalanceRaw);
            Assert.Equal(100m, entry.NewBalance);
            Assert.Null(entry.Difference);
        }

        /// <summary>
        /// Verifies that an unreadable posting leaves the target missing and that the next capture
        /// resolves it exactly once when the posting becomes readable.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldResolveTargetOnce_WhenPostingBecomesReadable()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 100m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            ExecuteSql("UPDATE Postings SET Amount = 'kaputt' WHERE AccountId = $id", ("$id", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var result = await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);
            Assert.Contains(account.Id, result.AccountsWithoutTarget);

            using (var db = _factory.CreateDbContext())
            {
                var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
                Assert.Null(entry.NewBalance);
                Assert.Null(entry.Difference);
                Assert.Equal(100m, entry.PreviousBalance);
            }

            ExecuteSql("UPDATE Postings SET Amount = '100' WHERE AccountId = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            await svc.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            using var db2 = _factory.CreateDbContext();
            var resolved = await db2.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(100m, resolved.NewBalance);
            Assert.Equal(0m, resolved.Difference);
            Assert.Equal(100m, resolved.PreviousBalance);
        }

        /// <summary>
        /// Verifies F14 on service level: when the bootstrap transaction cannot be committed, no
        /// subset of the runs survives — the marker stays open, no run exists, and after removing
        /// the cause the next attempt creates all runs completely.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureBootstrapAsync_ShouldRollBackAllRuns_WhenSaveFails()
        {
            var user1 = await AddUserAsync("u1");
            var user2 = await AddUserAsync("u2");
            ExecuteSql(@"CREATE TRIGGER reject_run_insert BEFORE INSERT ON AccountReconciliationRuns
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");

            var svc = CreateService();
            await Assert.ThrowsAnyAsync<Exception>(() => svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken));

            using (var db = _factory.CreateDbContext())
            {
                // atomic: no subset of the runs exists, the marker is still open
                Assert.Empty(await db.AccountReconciliationRuns.ToListAsync(TestContext.Current.CancellationToken));
                var marker = await db.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
                Assert.Null(marker.CompletedUtc);
            }

            // after removing the cause the next start creates every run completely
            ExecuteSql("DROP TRIGGER reject_run_insert");
            await svc.EnsureBootstrapAsync(TestContext.Current.CancellationToken);

            using var db2 = _factory.CreateDbContext();
            var runs = await db2.AccountReconciliationRuns.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, runs.Count);
            Assert.Contains(runs, r => r.OwnerUserId == user1.Id);
            Assert.Contains(runs, r => r.OwnerUserId == user2.Id);
            var completedMarker = await db2.AccountReconciliationBootstraps.SingleAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(completedMarker.CompletedUtc);
            Assert.Equal(2, completedMarker.RunCount);
        }

        /// <summary>
        /// Simple logger sink capturing formatted messages for concurrency assertions.
        /// </summary>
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

        /// <summary>
        /// Alternates the raw balance text of one account in a tight loop on its own connection
        /// until signalled to stop. Every write is a committed consistent balance change of the
        /// kind a concurrent booking produces, so any capture scan/write window overlapping the
        /// stream must trigger the optimistic capture guard.
        /// </summary>
        /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
        /// <param name="stop">Synchronisationsobjekt, über das die Writerschleife angehalten wird.</param>
        /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
        private Task RunBalanceWriterAsync(Guid accountId, ManualResetEventSlim stop, CancellationToken ct)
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
                // a unique random text per write: any single intervening write then proves itself
                // at the capture guard regardless of how many writes land inside the scan/write window
                cmd.CommandText = "UPDATE Accounts SET CurrentBalance = lower(hex(randomblob(8))) WHERE Id = $id";
                var p = cmd.CreateParameter();
                p.ParameterName = "$id";
                p.Value = accountId.ToString().ToUpperInvariant();
                cmd.Parameters.Add(p);
                while (!stop.Wait(1) && !ct.IsCancellationRequested)
                {
                    // paced but still several writes per scan window: the one-millisecond pause
                    // leaves the capture write transactions room to acquire the writer slot while
                    // a scan of several milliseconds still overlaps multiple committed writes
                    cmd.ExecuteNonQuery();
                    Interlocked.Increment(ref WriteCount);
                }
            }, ct);
        }

        /// <summary>Number of committed writer updates of the current test, for diagnostics.</summary>
        private int WriteCount;

        private string ReadScalar(string sql)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToString(cmd.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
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

        /// <summary>
        /// Verifies the optimistic capture under concurrency: a continuous stream of consistent
        /// balance writes overlaps the scan/write windows, the guard detects the intervening write
        /// and retries, and once the write stream ends the capture completes exactly once with the
        /// correct posting-derived target. A repeated capture stays a no-op.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldRetryAndCompleteExactlyOnce_WhenConcurrentWritesConflictWithCaptureGuard()
        {
            var ct = TestContext.Current.CancellationToken;
            // production databases run in WAL mode (migration): only there can a consistent write
            // stream overlap the deferred read scan instead of serializing behind it
            ExecuteSql("PRAGMA journal_mode=WAL;");
            Assert.Equal("wal", ReadScalar("PRAGMA journal_mode;"));
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            // enough postings for a scan window well above the write-stream commit interval
            await SeedPostingsAsync(account.Id, 20000, 1.00m);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var svc = new AccountReconciliationBaselineService(_factory, logger);
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunBalanceWriterAsync(account.Id, stopWriter, ct);
            await Task.Delay(50, ct); // let the write stream establish before the first scan

            var captureSw = System.Diagnostics.Stopwatch.StartNew();
            var captureTask = svc.EnsureCapturedAsync(user.Id, ct);
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < deadline && !logger.Contains("conflicted with a concurrent write"))
            {
                await Task.Delay(20, ct);
            }
            stopWriter.Set();
            await writerTask;
            await captureTask;
            captureSw.Stop();

            Assert.True(logger.Contains("conflicted with a concurrent write"),
                $"The capture guard never engaged although a continuous write stream overlapped every scan/write window. " +
                $"writes committed: {WriteCount}, capture duration: {captureSw.ElapsedMilliseconds} ms.");

            using (var db = _factory.CreateDbContext())
            {
                var entries = await db.AccountReconciliationEntries.ToListAsync(ct);
                Assert.Single(entries);
                Assert.Equal(20000m, entries[0].NewBalance);
                Assert.Equal(AccountReconciliationEntryStatus.Captured, entries[0].Status);
            }

            // exactly once: a repeated capture neither duplicates nor modifies the entry
            await svc.EnsureCapturedAsync(user.Id, ct);
            using var db2 = _factory.CreateDbContext();
            Assert.Equal(1, await db2.AccountReconciliationEntries.CountAsync(ct));
        }

        /// <summary>
        /// Verifies the bounded-conflict fallback of the capture: while the write stream never
        /// pauses, the capture defers the account after five conflicts instead of blocking writers
        /// behind a scan-length write transaction, persists nothing partial, and the next capture
        /// pass — the existing re-read of open runs — captures the account completely.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldDeferWithoutPartialStateAndRecapture_WhenConflictsAreSustained()
        {
            var ct = TestContext.Current.CancellationToken;
            ExecuteSql("PRAGMA journal_mode=WAL;");
            Assert.Equal("wal", ReadScalar("PRAGMA journal_mode;"));
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            await SeedPostingsAsync(account.Id, 20000, 1.00m);

            var logger = new ListLogger<AccountReconciliationBaselineService>();
            var svc = new AccountReconciliationBaselineService(_factory, logger);
            using var stopWriter = new ManualResetEventSlim(false);
            var writerTask = RunBalanceWriterAsync(account.Id, stopWriter, ct);
            await Task.Delay(50, ct);

            var captureTask = svc.EnsureCapturedAsync(user.Id, ct);
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < deadline && !logger.Contains("deferred after repeated concurrency conflicts"))
            {
                await Task.Delay(20, ct);
            }
            var incompleteResult = await captureTask;
            stopWriter.Set();
            await writerTask;

            Assert.True(logger.Contains("deferred after repeated concurrency conflicts"),
                "The capture never deferred although the write stream conflicted every attempt.");

            // the incompleteness is explicit in the result: the single-shot callers (rebuild,
            // restore) must abort before their first mutation when this list is not empty
            Assert.Contains(account.Id, incompleteResult.AccountsMissingCapture);

            // no partial state: the evidence commits in one transaction per account or not at all
            using (var db = _factory.CreateDbContext())
            {
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
                Assert.Empty(await db.AccountReconciliationAggregateEntries.ToListAsync(ct));
            }

            // resumption: the next pass re-reads the open run and captures the account completely
            var resumedResult = await svc.EnsureCapturedAsync(user.Id, ct);
            Assert.Empty(resumedResult.AccountsMissingCapture);
            using var db2 = _factory.CreateDbContext();
            var entry = await db2.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(20000m, entry.NewBalance);
            Assert.Equal(AccountReconciliationEntryStatus.Captured, entry.Status);
        }
    }
}
