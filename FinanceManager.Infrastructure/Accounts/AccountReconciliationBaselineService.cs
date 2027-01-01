using System.Diagnostics;
using System.Globalization;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure.Common;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Implements the baseline capture of the one-time account reconciliation: the installation-wide
/// bootstrap, the per-account capture of immutable evidence before any correction, and the capture
/// of restored accounts. Values are read as raw text and parsed individually, so a single corrupt
/// value becomes documented evidence (raw text, at most 100 characters) instead of failing the
/// whole read — unreadable values are never represented as zero. Lock contention is retried with
/// bounded attempts; input/output and corruption errors abort the operation without changes.
/// </summary>
public sealed class AccountReconciliationBaselineService : IAccountReconciliationBaselineService
{
    private static readonly int[] _retryDelaysMs = { 500, 1000, 2000, 4000 };

    private readonly IDbContextFactory<AppDbContext>? _dbContextFactory;
    private readonly AppDbContext? _sharedContext;
    private readonly ILogger<AccountReconciliationBaselineService> _logger;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="dbContextFactory">Factory for short-lived contexts with their own transactions.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    /// <remarks>
    /// This is the constructor the dependency-injection registration uses (through an explicit
    /// factory, because the shared-context constructor below has the same parameter count and the
    /// container cannot disambiguate the two).
    /// </remarks>
    public AccountReconciliationBaselineService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        ILogger<AccountReconciliationBaselineService> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates the service over an existing <see cref="AppDbContext"/>. The context is never disposed
    /// by this service. This constructor is a fallback for direct construction only: it exists for
    /// callers that cannot inject the registered service (parameterless fallback construction in
    /// the aggregate rebuild and the setup import) or that must capture on a caller-owned connection
    /// because the capture has to join an already open write transaction on that same connection —
    /// a scan on a second connection would block itself against that transaction. The productive
    /// dependency-injection path never uses this constructor: the container registration and the
    /// restore wiring pass the context-factory variant, whose capture runs before any write
    /// transaction of the caller begins.
    /// </summary>
    /// <param name="sharedContext">The caller-owned context reused for every operation.</param>
    /// <param name="logger">Logger.</param>
    public AccountReconciliationBaselineService(
        AppDbContext sharedContext,
        ILogger<AccountReconciliationBaselineService> logger)
    {
        _sharedContext = sharedContext ?? throw new ArgumentNullException(nameof(sharedContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private async Task<ContextLease> AcquireContextAsync(CancellationToken ct)
    {
        if (_sharedContext != null)
        {
            return new ContextLease(_sharedContext, owns: false);
        }
        var db = await _dbContextFactory!.CreateDbContextAsync(ct).ConfigureAwait(false);
        return new ContextLease(db, owns: true);
    }

    private readonly struct ContextLease : IAsyncDisposable
    {
        public ContextLease(AppDbContext db, bool owns)
        {
            Db = db;
            _owns = owns;
        }

        public AppDbContext Db { get; }
        private readonly bool _owns;

        public async ValueTask DisposeAsync()
        {
            if (_owns)
            {
                await Db.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public async Task EnsureBootstrapAsync(CancellationToken ct = default)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
            var db = lease.Db;
            var marker = await db.AccountReconciliationBootstraps
                .SingleOrDefaultAsync(b => b.Id == AccountReconciliationBootstrap.SingletonId, ct).ConfigureAwait(false);
            if (marker == null || marker.CompletedUtc.HasValue)
            {
                return;
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            // re-check inside the write transaction: a concurrent bootstrap may have finished meanwhile
            marker = await db.AccountReconciliationBootstraps
                .SingleOrDefaultAsync(b => b.Id == AccountReconciliationBootstrap.SingletonId, ct).ConfigureAwait(false);
            if (marker == null || marker.CompletedUtc.HasValue)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                return;
            }

            var userIds = await db.Users.Select(u => u.Id).ToListAsync(ct).ConfigureAwait(false);
            var usersWithRun = await db.AccountReconciliationRuns.Select(r => r.OwnerUserId).ToListAsync(ct).ConfigureAwait(false);
            var missing = userIds.Except(usersWithRun).ToList();
            foreach (var userId in missing)
            {
                db.AccountReconciliationRuns.Add(new AccountReconciliationRun(userId));
            }
            marker.Complete(missing.Count);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Account reconciliation bootstrap completed with {RunCount} runs", missing.Count);
        }, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<AccountBaselineCaptureResult> EnsureCapturedAsync(Guid userId, CancellationToken ct = default)
    {
        await EnsureBootstrapAsync(ct).ConfigureAwait(false);
        return await CaptureCoreAsync(userId, useRestoredSource: false, clearRestoreMarker: false, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<AccountBaselineCaptureResult> CaptureRestoredAsync(Guid userId, CancellationToken ct = default)
    {
        return await CaptureCoreAsync(userId, useRestoredSource: true, clearRestoreMarker: true, ct).ConfigureAwait(false);
    }

    private async Task<AccountBaselineCaptureResult> CaptureCoreAsync(Guid userId, bool useRestoredSource, bool clearRestoreMarker, CancellationToken ct)
    {
        Guid runId;
        bool interruptedRestore;
        await using (var lease = await AcquireContextAsync(ct).ConfigureAwait(false))
        {
            var db = lease.Db;
            var run = await db.AccountReconciliationRuns.AsNoTracking()
                .SingleOrDefaultAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false);
            if (run == null || run.Status == AccountReconciliationStatus.Completed)
            {
                return AccountBaselineCaptureResult.Empty;
            }
            runId = run.Id;
            interruptedRestore = run.RestoreStartedUtc.HasValue;
        }

        var unreadableBalance = new List<Guid>();
        var withoutTarget = new List<Guid>();

        // Bounded completeness rounds: a guard conflict deferral is transient, so accounts left
        // without an entry are retried inside the same call before incompleteness is reported.
        // The rounds are strictly bounded because the single-shot callers (aggregate rebuild,
        // backup restore) must be able to abort before their first mutation instead of waiting
        // indefinitely, and because the multi-pass reconciliation re-invokes the capture anyway.
        // Account ids and captured ids are re-queried every round: accounts deleted concurrently
        // drop out of the missing set (nothing to capture for them), accounts created concurrently
        // join it.
        const int maxCaptureRounds = 3;
        var roundDelaysMs = new[] { 500, 2000 };
        var missingCapture = new List<Guid>();
        for (var round = 0; round < maxCaptureRounds; round++)
        {
            ct.ThrowIfCancellationRequested();
            if (round > 0)
            {
                _logger.LogInformation("Baseline capture of user {UserId} still misses {MissingCount} account entries, completeness retry round {Round} of {MaxRounds}", userId, missingCapture.Count, round + 1, maxCaptureRounds);
                await Task.Delay(TimeSpan.FromMilliseconds(roundDelaysMs[round - 1]), ct).ConfigureAwait(false);
            }

            List<Guid> accountIds;
            HashSet<Guid> capturedIds;
            await using (var lease = await AcquireContextAsync(ct).ConfigureAwait(false))
            {
                var db = lease.Db;
                accountIds = await db.Accounts.AsNoTracking()
                    .Where(a => a.OwnerUserId == userId)
                    .OrderBy(a => a.Id)
                    .Select(a => a.Id)
                    .ToListAsync(ct).ConfigureAwait(false);
                capturedIds = (await db.AccountReconciliationEntries.AsNoTracking()
                    .Where(e => e.RunId == runId)
                    .Select(e => e.AccountId)
                    .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();
            }

            var capturePacingWork = Stopwatch.StartNew();
            foreach (var accountId in accountIds)
            {
                ct.ThrowIfCancellationRequested();
                if (capturedIds.Contains(accountId))
                {
                    continue;
                }
                if (_sharedContext == null)
                {
                    // Cooperative pacing between two substantial account captures, always outside any
                    // transaction. Only the factory-owned variant may pause here: it never runs inside
                    // a write transaction of a caller, while the shared-context variant can join the
                    // open write transaction of a rebuild or restore — stretching that transaction would
                    // block concurrent writers, so the shared path stays unpaced by design.
                    await AccountIntegrityScanPacing.PauseBetweenAccountsAfterWorkAsync(capturePacingWork, ct).ConfigureAwait(false);
                }
                var outcome = await CaptureAccountAsync(userId, runId, accountId, useRestoredSource, interruptedRestore, ct).ConfigureAwait(false);
                if (outcome.BalanceUnreadable)
                {
                    unreadableBalance.Add(accountId);
                }
                if (outcome.TargetMissing)
                {
                    withoutTarget.Add(accountId);
                }
            }

            // fresh completeness state after the capture attempts of this round
            await using (var lease = await AcquireContextAsync(ct).ConfigureAwait(false))
            {
                var db = lease.Db;
                var currentAccountIds = await db.Accounts.AsNoTracking()
                    .Where(a => a.OwnerUserId == userId)
                    .Select(a => a.Id)
                    .ToListAsync(ct).ConfigureAwait(false);
                var currentCapturedIds = (await db.AccountReconciliationEntries.AsNoTracking()
                    .Where(e => e.RunId == runId)
                    .Select(e => e.AccountId)
                    .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();
                missingCapture = currentAccountIds.Where(id => !currentCapturedIds.Contains(id)).ToList();
            }
            if (missingCapture.Count == 0)
            {
                break;
            }
        }
        if (missingCapture.Count > 0)
        {
            _logger.LogWarning("Baseline capture of user {UserId} incomplete after all capture rounds: {MissingCount} account(s) have no protocol entry because of sustained concurrent writes", userId, missingCapture.Count);
        }

        // E4 later readable: resolve a missing target exactly once for entries already captured
        await ResolveMissingTargetsAsync(userId, runId, ct).ConfigureAwait(false);

        // Accounts whose entries still lack a target after this re-resolution are currently not
        // computable at all. They must be part of the result even when their capture happened in an
        // earlier pass or run: the aggregate rebuild derives its destructive-read exclusion from this
        // list, and a one-shot list loses the guard as soon as the first capture has passed, so the
        // rebuild would delete every aggregate row of the user and then fail reading the corrupt
        // posting - leaving even fully consistent accounts without any aggregate rows.
        // The same persistence requirement applies to unreadable balances: the rebuild replaces them
        // set-based before it materializes any account. When the capture ran in an earlier pass and
        // the process ended before the repair, the corrupt balance text is still stored; without the
        // persistent evidence the rebuild would delete the aggregates first and then fail reading
        // the corrupt balance - a repeat abort after the destructive step.
        await using (var lease = await AcquireContextAsync(ct).ConfigureAwait(false))
        {
            var db = lease.Db;
            var protocolEntries = await db.AccountReconciliationEntries.AsNoTracking()
                .Where(e => e.RunId == runId)
                .Select(e => new { e.AccountId, e.NewBalance, e.Status, e.PreviousBalanceRaw })
                .ToListAsync(ct).ConfigureAwait(false);
            foreach (var entry in protocolEntries)
            {
                if (entry.NewBalance == null && entry.Status == AccountReconciliationEntryStatus.Captured
                    && !withoutTarget.Contains(entry.AccountId))
                {
                    withoutTarget.Add(entry.AccountId);
                }
                if (entry.PreviousBalanceRaw != null && !unreadableBalance.Contains(entry.AccountId))
                {
                    unreadableBalance.Add(entry.AccountId);
                }
            }
        }

        // The restore interruption marker is cleared only after proven capture completeness:
        // while any existing account lacks an entry, the restore that introduced it has no durable
        // evidence yet and is therefore still interrupted by definition. Keeping the marker has two
        // effects: the next capture (the continuation enqueued for open runs at every application
        // start and after every restore) records the correct InterruptedRestore provenance instead
        // of a false pre-restore one, and the interruption notification keeps its restore part.
        if (clearRestoreMarker)
        {
            if (missingCapture.Count == 0)
            {
                await ExecuteWithRetryAsync(async () =>
                {
                    await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
                    var db = lease.Db;
                    var run = await db.AccountReconciliationRuns.SingleOrDefaultAsync(r => r.Id == runId, ct).ConfigureAwait(false);
                    if (run != null)
                    {
                        run.ClearRestoreStarted();
                        await db.SaveChangesAsync(ct).ConfigureAwait(false);
                    }
                }, ct).ConfigureAwait(false);
            }
            else
            {
                _logger.LogWarning("Restore interruption marker of run {RunId} is kept because the capture is incomplete ({MissingCount} account(s) without entry); the continuation captures them with interrupted-restore provenance", runId, missingCapture.Count);
            }
        }

        return new AccountBaselineCaptureResult(unreadableBalance, withoutTarget, missingCapture);
    }

    private readonly record struct CaptureOutcome(bool BalanceUnreadable, bool TargetMissing);

    /// <summary>
    /// Scan snapshot of one account taken inside a short deferred read transaction.
    /// </summary>
    /// <param name="AccountRow">Rohzeile des Kontos mit Namens- und Saldo-Snapshot.</param>
    /// <param name="Postings">Lesergebnis der Bankbuchungen des Kontos.</param>
    /// <param name="Aggregates">Lesergebnis der Aggregatzeilen des Kontos.</param>
    /// <value>Konsistenter Scan-Snapshot eines Kontos für die Capture-Analyse.</value>
    private readonly record struct CaptureScan(
        SqliteAccountRawReader.AccountRow AccountRow,
        SqliteAccountRawReader.PostingReadResult Postings,
        SqliteAccountRawReader.AggregateReadResult Aggregates);

    /// <summary>
    /// Pure in-memory capture analysis of an immutable scan snapshot. The factory-owned optimistic
    /// capture computes it before opening the write transaction so the writer slot is not held for
    /// the posting aggregation; shared-transaction mode receives the same values computed inside its
    /// caller-owned transaction because there a separate scan transaction is impossible.
    /// </summary>
    /// <param name="PreviousBalance">Vorheriger gebuchter Saldo, sofern lesbar.</param>
    /// <param name="PreviousBalanceRaw">Unveränderte Rohdarstellung des vorherigen Saldos.</param>
    /// <param name="BalanceUnreadable">Kennzeichnet, dass der vorherige Saldo nicht interpretiert werden konnte.</param>
    /// <param name="NewBalance">Neu berechneter Zielsaldo, sofern ermittelbar.</param>
    /// <param name="Deviations">Erkannte Aggregatabweichungen des Kontos.</param>
    /// <value>Reine Analyse des Scan-Snapshots mit Salden und Abweichungen.</value>
    private readonly record struct CaptureAnalysis(
        decimal? PreviousBalance,
        string? PreviousBalanceRaw,
        bool BalanceUnreadable,
        decimal? NewBalance,
        IReadOnlyList<AccountIntegrityComparer.Deviation> Deviations);

    private async Task<CaptureOutcome> CaptureAccountAsync(Guid userId, Guid runId, Guid accountId, bool useRestoredSource, bool interruptedRestore, CancellationToken ct)
    {
        if (_sharedContext != null)
        {
            // Shared-connection mode: only reached through direct construction, never through the
            // productive dependency-injection registration (the factory variant below). The mode
            // exists for callers that capture on a caller-owned connection because an already open
            // write transaction on that very connection must contain the capture: a scan on a
            // second connection would block itself against the caller, and a separate deferred
            // scan transaction on the same connection is impossible while that transaction is open.
            // The writer slot is then already occupied by the caller for the whole enclosing
            // operation, so scanning inside the write transaction does not extend anyone's writer
            // wait here.
            return await ExecuteWithRetryAsync(async () =>
                await CaptureAccountInSingleTransactionAsync(userId, runId, accountId, useRestoredSource, interruptedRestore, ct).ConfigureAwait(false),
                ct).ConfigureAwait(false);
        }

        // Factory mode (the bootstrap capture during the reconciliation, overlapping the booking
        // operation): optimistic capture after the proven correction pattern. The scan runs in a
        // deferred read transaction that never takes the writer slot — scanning inside BEGIN
        // IMMEDIATE held the database writer slot for the whole scan length and starved concurrent
        // writers for seconds in the load measurement. The write transaction afterwards is short
        // and guarded by the re-read balance text; on repeated conflicts the account is left
        // without an entry and is captured again by the next pass (the re-read of open runs picks
        // up exactly the accounts that still lack an entry).
        return await ExecuteWithRetryAsync(async () =>
        {
            for (var attempt = 0; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                var scan = await ScanAccountForCaptureAsync(accountId, ct).ConfigureAwait(false);
                if (scan == null)
                {
                    // account deleted concurrently — nothing to capture
                    return new CaptureOutcome(false, false);
                }

                var persisted = await TryPersistCaptureAsync(userId, runId, accountId, scan.Value, useRestoredSource, interruptedRestore, ct).ConfigureAwait(false);
                if (persisted.HasValue)
                {
                    return persisted.Value;
                }
                if (attempt >= 4)
                {
                    // five conflicts in a row: sustained concurrent writes on exactly this account.
                    // The account keeps no partial state (the evidence is written in one commit or
                    // not at all). The neutral outcome is deliberate: unreadable flags must only
                    // report persisted evidence, because the aggregate rebuild derives its
                    // destructive-read exclusion from them. The missing entry itself is not lost:
                    // the enclosing completeness rounds retry the capture inside this call, and
                    // accounts still missing afterwards are reported in the capture result, where
                    // the single-shot callers abort before any mutation and the multi-pass
                    // reconciliation picks them up in its next pass.
                    _logger.LogWarning("Baseline capture of account {AccountId} deferred after repeated concurrency conflicts; the capture is retried in the completeness rounds and the next pass", accountId);
                    return new CaptureOutcome(false, false);
                }
                _logger.LogDebug("Baseline capture of account {AccountId} conflicted with a concurrent write, retry {Attempt}", accountId, attempt + 1);
                await Task.Delay(TimeSpan.FromMilliseconds(25 * (attempt + 1)), ct).ConfigureAwait(false);
            }
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads one account in a short deferred read transaction. Deferred matters: the scan of a
    /// large account takes far longer than the capture write itself, and a write transaction
    /// (SQLite BEGIN IMMEDIATE, the EF default) would hold the database writer slot for the whole
    /// scan. In WAL mode the deferred scan never blocks concurrent writers while keeping a
    /// consistent snapshot. Only used in factory mode; the shared-connection mode cannot open a
    /// second transaction on the caller-owned connection.
    /// </summary>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Den konsistenten Scan-Snapshot des Kontos oder null, wenn das Konto nicht vollständig gelesen werden kann.</returns>
    private async Task<CaptureScan?> ScanAccountForCaptureAsync(Guid accountId, CancellationToken ct)
    {
        await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
        var db = lease.Db;
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
        }
        await using var tx = ((Microsoft.Data.Sqlite.SqliteConnection)conn).BeginTransaction(deferred: true);
        var dbtx = (System.Data.Common.DbTransaction)tx;

        var accountRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        if (accountRow == null)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return null;
        }
        var postingsRead = await SqliteAccountRawReader.ReadPostingsAsync(conn, dbtx, accountId, ct, AccountIntegrityScanPacing.BatchRows, AccountIntegrityScanPacing.BatchDelayMilliseconds).ConfigureAwait(false);
        var aggregatesRead = await SqliteAccountRawReader.ReadAggregatesAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        await tx.RollbackAsync(ct).ConfigureAwait(false);
        return new CaptureScan(accountRow.Value, postingsRead, aggregatesRead);
    }

    /// <summary>
    /// Persists the scan-derived capture evidence in one short write transaction guarded by the
    /// account row. Returns the capture outcome, or null when the guard detected a concurrent
    /// write and the scan has to be repeated. The guard re-reads only the account row: every
    /// consistent posting write changes the carried-forward balance atomically with the postings
    /// and aggregates, so an unchanged balance text proves that no consistent write intervened
    /// since the scan — the evidence then documents exactly the current pre-correction state.
    /// Evidence and protocol state stay atomic: the entry and all its detail rows commit together.
    /// </summary>
    /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
    /// <param name="runId">Eindeutige ID des Reconciliation-Laufs.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="scan">Unveränderlicher Scan-Snapshot des Kontos.</param>
    /// <param name="useRestoredSource">Kennzeichnet, ob die wiederhergestellten Rohwerte als Capture-Quelle gelten.</param>
    /// <param name="interruptedRestore">Kennzeichnet, ob die Erfassung aus einer unterbrochenen Wiederherstellung stammt.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Das persistierte Capture-Ergebnis oder null, wenn eine gleichzeitige Schreibung erkannt wurde.</returns>
    private async Task<CaptureOutcome?> TryPersistCaptureAsync(Guid userId, Guid runId, Guid accountId, CaptureScan scan, bool useRestoredSource, bool interruptedRestore, CancellationToken ct)
    {
        // Pure CPU work over the immutable scan snapshot belongs outside the writer slot. The
        // guard below still decides whether this exact snapshot may be persisted.
        var analysis = AnalyzeCaptureScan(scan, useRestoredSource, interruptedRestore);

        await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
        var db = lease.Db;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct).ConfigureAwait(false);

        // skip when a concurrent capture already stored the entry (unique index backed idempotency)
        var exists = await db.AccountReconciliationEntries
            .AnyAsync(e => e.RunId == runId && e.AccountId == accountId, ct).ConfigureAwait(false);
        if (exists)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return new CaptureOutcome(false, false);
        }

        var conn = db.Database.GetDbConnection();
        var dbtx = tx.GetDbTransaction();

        var guardRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        if (guardRow == null)
        {
            // account deleted concurrently — nothing to capture
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return new CaptureOutcome(false, false);
        }
        if (!string.Equals(guardRow.Value.BalanceRaw, scan.AccountRow.BalanceRaw, StringComparison.Ordinal))
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return null;
        }

        var outcome = AddCaptureRows(db, userId, runId, accountId, scan, useRestoredSource, interruptedRestore, analysis);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return outcome;
    }

    /// <summary>
    /// Shared-connection capture in one write transaction: scan and insert inside the same
    /// transaction, because the caller-owned connection cannot host a separate scan transaction.
    /// </summary>
    /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
    /// <param name="runId">Eindeutige ID des Reconciliation-Laufs.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="useRestoredSource">Kennzeichnet, ob die wiederhergestellten Rohwerte als Capture-Quelle gelten.</param>
    /// <param name="interruptedRestore">Kennzeichnet, ob die Erfassung aus einer unterbrochenen Wiederherstellung stammt.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Das innerhalb der gemeinsamen Transaktion erzeugte Capture-Ergebnis.</returns>
    private async Task<CaptureOutcome> CaptureAccountInSingleTransactionAsync(Guid userId, Guid runId, Guid accountId, bool useRestoredSource, bool interruptedRestore, CancellationToken ct)
    {
        await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
        var db = lease.Db;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct).ConfigureAwait(false);

        // skip when a concurrent capture already stored the entry (unique index backed idempotency)
        var exists = await db.AccountReconciliationEntries
            .AnyAsync(e => e.RunId == runId && e.AccountId == accountId, ct).ConfigureAwait(false);
        if (exists)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return new CaptureOutcome(false, false);
        }

        var conn = db.Database.GetDbConnection();
        var dbtx = tx.GetDbTransaction();

        // account row: name and raw balance (central corruption-tolerant reader)
        var accountRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        if (accountRow == null)
        {
            // account deleted concurrently — nothing to capture
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return new CaptureOutcome(false, false);
        }

        // postings and aggregate rows of the account, raw values (central corruption-tolerant reader)
        var postingsRead = await SqliteAccountRawReader.ReadPostingsAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        var aggregatesRead = await SqliteAccountRawReader.ReadAggregatesAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);

        var outcome = AddCaptureRows(db, userId, runId, accountId, new CaptureScan(accountRow.Value, postingsRead, aggregatesRead), useRestoredSource, interruptedRestore);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return outcome;
    }

    /// <summary>
    /// Computes the pure in-memory capture analysis of an immutable scan snapshot. The method is
    /// separate from the change-tracker inserts so the optimistic capture can execute the expensive
    /// aggregation before opening its short write transaction.
    /// </summary>
    /// <param name="scan">Unveränderlicher Scan-Snapshot des Kontos.</param>
    /// <param name="useRestoredSource">Kennzeichnet, ob die wiederhergestellten Rohwerte als Capture-Quelle gelten.</param>
    /// <param name="interruptedRestore">Kennzeichnet, ob die Erfassung aus einer unterbrochenen Wiederherstellung stammt.</param>
    /// <returns>Die aus dem Snapshot abgeleitete Capture-Analyse.</returns>
    private static CaptureAnalysis AnalyzeCaptureScan(CaptureScan scan, bool useRestoredSource, bool interruptedRestore)
    {
        var balanceRaw = scan.AccountRow.BalanceRaw;

        decimal? previousBalance = null;
        string? previousBalanceRaw = null;
        var balanceUnreadable = false;
        if (balanceRaw == null || !decimal.TryParse(balanceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedBalance))
        {
            balanceUnreadable = true;
            previousBalanceRaw = balanceRaw ?? string.Empty;
        }
        else
        {
            previousBalance = parsedBalance;
        }

        var postings = scan.Postings.Postings;
        var postingUnreadable = scan.Postings.HasUnreadable;
        decimal? newBalance = postingUnreadable ? null : AccountIntegrityComparer.ComputeTargetBalance(postings);

        var aggregateRows = scan.Aggregates.Rows;
        var unreadableAggregateDetails = scan.Aggregates.UnreadableRows;

        // during an interrupted restore aggregate deviations are not itemized, because the
        // restore builds the aggregates only at its end
        var itemizeAggregates = !interruptedRestore && !useRestoredSource;
        var deviations = itemizeAggregates
            ? AccountIntegrityComparer.CompareAggregates(postings, aggregateRows)
            : new List<AccountIntegrityComparer.Deviation>();

        // an unreadable row with a parseable dimension occupies that dimension: the row exists,
        // so it is not missing — the unreadable detail is the accurate evidence. Suppressing the
        // missing deviation also avoids the collision of both details at the unique index
        // (EntryId + DateKind + Period + PeriodStart).
        if (itemizeAggregates && unreadableAggregateDetails.Count > 0)
        {
            var unreadableDimensions = unreadableAggregateDetails
                .Where(u => u.DateKind.HasValue && u.Period.HasValue && u.PeriodStart.HasValue)
                .Select(u => (u.DateKind!.Value, u.Period!.Value, u.PeriodStart!.Value))
                .ToHashSet();
            if (unreadableDimensions.Count > 0)
            {
                deviations = deviations
                    .Where(d => d.Kind != AggregateDeviationKind.Missing
                        || !unreadableDimensions.Contains((d.DateKind, d.Period, d.PeriodStart)))
                    .ToList();
            }
        }

        return new CaptureAnalysis(previousBalance, previousBalanceRaw, balanceUnreadable, newBalance, deviations);
    }

    /// <summary>
    /// Adds the protocol entry and its aggregate detail rows computed from the scan snapshot to the
    /// context. The caller owns the transaction and the commit. When <paramref name="precomputedAnalysis"/>
    /// is null the analysis is computed here; shared-transaction mode uses that fallback because scan
    /// and write intentionally share the caller-owned transaction there.
    /// </summary>
    /// <param name="db">Entity-Framework-Kontext der Testdatenbank.</param>
    /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
    /// <param name="runId">Eindeutige ID des Reconciliation-Laufs.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="scan">Unveränderlicher Scan-Snapshot des Kontos.</param>
    /// <param name="useRestoredSource">Kennzeichnet, ob die wiederhergestellten Rohwerte als Capture-Quelle gelten.</param>
    /// <param name="interruptedRestore">Kennzeichnet, ob die Erfassung aus einer unterbrochenen Wiederherstellung stammt.</param>
    /// <param name="precomputedAnalysis">Optional bereits berechnete Capture-Analyse; bei null wird sie im Schreibvorgang ermittelt.</param>
    /// <returns>Das aus den eingefügten Protokollzeilen resultierende Capture-Ergebnis.</returns>
    private static CaptureOutcome AddCaptureRows(AppDbContext db, Guid userId, Guid runId, Guid accountId, CaptureScan scan, bool useRestoredSource, bool interruptedRestore, CaptureAnalysis? precomputedAnalysis = null)
    {
        var analysis = precomputedAnalysis ?? AnalyzeCaptureScan(scan, useRestoredSource, interruptedRestore);
        var accountName = scan.AccountRow.Name;
        if (string.IsNullOrWhiteSpace(accountName))
        {
            accountName = "Unbenanntes Konto";
        }

        var postingUnreadable = scan.Postings.HasUnreadable;
        var unreadableAggregateDetails = scan.Aggregates.UnreadableRows;

        var source = useRestoredSource
            ? AccountReconciliationBaselineSource.Restored
            : (interruptedRestore ? AccountReconciliationBaselineSource.InterruptedRestore : AccountReconciliationBaselineSource.Existing);

        var itemizeAggregates = !interruptedRestore && !useRestoredSource;
        var deviations = analysis.Deviations;
        var wrongCount = deviations.Count(d => d.Kind == AggregateDeviationKind.WrongAmount);
        var missingCount = deviations.Count(d => d.Kind == AggregateDeviationKind.Missing);
        var surplusCount = deviations.Count(d => d.Kind == AggregateDeviationKind.Surplus);
        var unreadableCount = itemizeAggregates ? unreadableAggregateDetails.Count : 0;
        decimal? largest = deviations
            .Where(d => d.PreviousAmount.HasValue)
            .Select(d => (decimal?)Math.Abs(d.NewAmount - d.PreviousAmount!.Value))
            .Concat(deviations.Where(d => !d.PreviousAmount.HasValue).Select(d => (decimal?)Math.Abs(d.NewAmount)))
            .DefaultIfEmpty(null)
            .Max();

        var entry = new AccountReconciliationEntry(
            userId, runId, accountId, accountName,
            analysis.PreviousBalance, analysis.PreviousBalanceRaw, analysis.NewBalance, source,
            wrongCount, missingCount, surplusCount, unreadableCount, largest);
        db.AccountReconciliationEntries.Add(entry);

        // details share one dimension key space: duplicate aggregate rows (pathological) could
        // otherwise collide at the unique index and fail the whole capture. The first detail of
        // a dimension wins; the capture succeeding is more important than the duplicate evidence.
        var writtenDetailDimensions = new HashSet<(AggregateDateKind?, AggregatePeriod?, DateTime?)>();
        foreach (var deviation in deviations)
        {
            writtenDetailDimensions.Add((deviation.DateKind, deviation.Period, deviation.PeriodStart));
            db.AccountReconciliationAggregateEntries.Add(new AccountReconciliationAggregateEntry(
                userId, entry.Id, deviation.DateKind, deviation.Period, deviation.PeriodStart,
                deviation.Kind, deviation.PreviousAmount, null, deviation.NewAmount));
        }
        if (itemizeAggregates)
        {
            foreach (var unreadable in unreadableAggregateDetails)
            {
                var dimensionKey = (unreadable.DateKind, unreadable.Period, unreadable.PeriodStart);
                if (unreadable.DateKind.HasValue && unreadable.Period.HasValue && unreadable.PeriodStart.HasValue
                    && !writtenDetailDimensions.Add(dimensionKey))
                {
                    continue;
                }
                db.AccountReconciliationAggregateEntries.Add(new AccountReconciliationAggregateEntry(
                    userId, entry.Id, unreadable.DateKind, unreadable.Period, unreadable.PeriodStart,
                    AggregateDeviationKind.Unreadable, null, unreadable.RawValue, null));
            }
        }

        return new CaptureOutcome(analysis.BalanceUnreadable, postingUnreadable);
    }

    private async Task ResolveMissingTargetsAsync(Guid userId, Guid runId, CancellationToken ct)
    {
        List<(Guid EntryId, Guid AccountId)> openEntries;
        await using (var lease = await AcquireContextAsync(ct).ConfigureAwait(false))
        {
            var db = lease.Db;
            openEntries = await db.AccountReconciliationEntries.AsNoTracking()
                .Where(e => e.RunId == runId && e.NewBalance == null && e.Status == AccountReconciliationEntryStatus.Captured)
                .Select(e => new ValueTuple<Guid, Guid>(e.Id, e.AccountId))
                .ToListAsync(ct).ConfigureAwait(false);
        }

        foreach (var (entryId, accountId) in openEntries)
        {
            ct.ThrowIfCancellationRequested();
            if (_sharedContext != null)
            {
                await ResolveMissingTargetInSingleTransactionAsync(entryId, accountId, ct).ConfigureAwait(false);
            }
            else
            {
                await ResolveMissingTargetOptimisticAsync(entryId, accountId, ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Shared-connection target resolution in one write transaction; see
    /// <see cref="CaptureAccountInSingleTransactionAsync"/> for why the scan cannot be separated here.
    /// </summary>
    /// <param name="entryId">Eindeutige ID des Protokolleintrags.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    private async Task ResolveMissingTargetInSingleTransactionAsync(Guid entryId, Guid accountId, CancellationToken ct)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
            var db = lease.Db;
            await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            var entry = await db.AccountReconciliationEntries
                .SingleOrDefaultAsync(e => e.Id == entryId, ct).ConfigureAwait(false);
            if (entry == null || entry.NewBalance.HasValue || entry.Status != AccountReconciliationEntryStatus.Captured)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                return;
            }

            var conn = db.Database.GetDbConnection();
            var dbtx = tx.GetDbTransaction();
            // central corruption-tolerant reader: a single corrupt posting means no target
            var postingsRead = await SqliteAccountRawReader.ReadPostingsAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);

            if (!postingsRead.HasUnreadable)
            {
                // exactly once: the domain throws when a target already exists
                entry.ResolveTarget(AccountIntegrityComparer.ComputeTargetBalance(postingsRead.Postings));
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Factory-mode target resolution after the proven scan/guard pattern: the posting scan runs
    /// in a deferred read transaction that never takes the writer slot, the resolution write is
    /// short and guarded by the re-read balance text. On repeated conflicts the entry stays
    /// unresolved and is picked up again by the next capture pass, which re-queries exactly the
    /// captured entries without a target.
    /// </summary>
    /// <param name="entryId">Eindeutige ID des Protokolleintrags.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    private async Task ResolveMissingTargetOptimisticAsync(Guid entryId, Guid accountId, CancellationToken ct)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            for (var attempt = 0; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                var scan = await ScanAccountForCaptureAsync(accountId, ct).ConfigureAwait(false);
                if (scan == null || scan.Value.Postings.HasUnreadable)
                {
                    return; // account gone or target still not computable — nothing to resolve
                }
                var targetBalance = AccountIntegrityComparer.ComputeTargetBalance(scan.Value.Postings.Postings);

                var resolved = await TryResolveMissingTargetAsync(entryId, accountId, scan.Value, targetBalance, ct).ConfigureAwait(false);
                if (resolved)
                {
                    return;
                }
                if (attempt >= 4)
                {
                    _logger.LogWarning("Target resolution of entry {EntryId} deferred after repeated concurrency conflicts; the next pass resolves it again", entryId);
                    return;
                }
                await Task.Delay(TimeSpan.FromMilliseconds(25 * (attempt + 1)), ct).ConfigureAwait(false);
            }
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies the scan-derived target resolution in one short write transaction guarded by the
    /// account row, exactly like the capture write. Returns false when the guard detected a
    /// concurrent write and the scan has to be repeated.
    /// </summary>
    /// <param name="entryId">Eindeutige ID des Protokolleintrags.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="scan">Unveränderlicher Scan-Snapshot des Kontos.</param>
    /// <param name="targetBalance">Aus den Buchungen berechneter Zielsaldo.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>True, wenn die Zielauflösung geschrieben wurde; false bei erkannter Schreibkonkurrenz.</returns>
    private async Task<bool> TryResolveMissingTargetAsync(Guid entryId, Guid accountId, CaptureScan scan, decimal targetBalance, CancellationToken ct)
    {
        await using var lease = await AcquireContextAsync(ct).ConfigureAwait(false);
        var db = lease.Db;
        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        var entry = await db.AccountReconciliationEntries
            .SingleOrDefaultAsync(e => e.Id == entryId, ct).ConfigureAwait(false);
        if (entry == null || entry.NewBalance.HasValue || entry.Status != AccountReconciliationEntryStatus.Captured)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return true; // nothing to resolve — not a conflict
        }

        var conn = db.Database.GetDbConnection();
        var dbtx = tx.GetDbTransaction();
        var guardRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        if (guardRow == null)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return true; // account deleted concurrently — nothing to resolve
        }
        if (!string.Equals(guardRow.Value.BalanceRaw, scan.AccountRow.BalanceRaw, StringComparison.Ordinal))
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return false;
        }

        // exactly once: the domain throws when a target already exists
        entry.ResolveTarget(targetBalance);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return true;
    }

    private async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await operation().ConfigureAwait(false);
            }
            catch (Exception ex) when (SqliteLockContentionDetector.IsContention(ex) && attempt < _retryDelaysMs.Length)
            {
                _logger.LogWarning("SQLite lock contention during reconciliation baseline capture, retry {Attempt} of {Max}", attempt + 1, _retryDelaysMs.Length);
                await Task.Delay(_retryDelaysMs[attempt], ct).ConfigureAwait(false);
            }
        }
    }

    private async Task ExecuteWithRetryAsync(Func<Task> operation, CancellationToken ct)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await operation().ConfigureAwait(false);
            return true;
        }, ct).ConfigureAwait(false);
    }
}
