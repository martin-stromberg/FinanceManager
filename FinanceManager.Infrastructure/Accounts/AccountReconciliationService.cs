using System.Data;
using System.Diagnostics;
using System.Globalization;
using FinanceManager.Application;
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
/// Executes the one-time account reconciliation of a user. Per account a short write transaction
/// re-reads the raw values, corrects the carried-forward balance only when it deviates, corrects
/// exactly the diverging aggregate rows (wrong amounts adjusted, missing rows inserted, surplus
/// and unreadable rows deleted and reinserted correctly) and completes the protocol entry
/// atomically with the correction. Before completion a verification pass re-checks exactly the
/// accounts with a protocol entry; a missing entry or a remaining deviation triggers another
/// pass, at most three in total. The final transaction verifies completeness, marks entries of
/// removed accounts as <see cref="AccountReconciliationEntryStatus.AccountRemoved"/> and finishes
/// the run with the counts of the protocol entries. Accounts whose target cannot be computed
/// (unreadable posting, E4) stay unchanged while the other accounts finish; the run then ends
/// failed with <see cref="AccountReconciliationErrorCodes.TargetUnreadable"/>. Lock contention is
/// retried with bounded attempts; corruption and write failures end the run with the classified
/// technical error code.
/// </summary>
public sealed class AccountReconciliationService : IAccountReconciliationService
{
    private const int MaxPasses = 3;

    // Cooperative scan pacing: the full scans of capture, correction and verification are heavy
    // read streams over the whole posting stock. Executed strictly back to back they saturate the
    // read path of the server process for the complete run duration and measurably inflate the
    // user-perceived latency of concurrent page calls — most visibly the account card during the
    // gapless verification phase. In WAL mode the uninterrupted chain of read snapshots additionally
    // starves the checkpointing of the concurrently written log, so the read cost of interactive
    // work grows cumulatively over the gapless phase. The scan is background maintenance, so it
    // yields deliberately: a short pause between two account units, always outside any transaction,
    // opens regular reader-free windows in which the checkpoint can reset the log and interactive
    // queries interleave, and a cooperative batch pause inside the long posting streams lowers the
    // duty cycle of the per-account scan monoliths themselves. The pacing changes nothing about
    // what is scanned, corrected or verified — every account is still fully scanned in every
    // pass — it only stretches the scan over a longer wall-clock window, which the one-time
    // reconciliation tolerates by design. The concrete duty cycle lives in
    // <see cref="AccountIntegrityScanPacing"/> and is shared with the baseline capture.

    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IAccountReconciliationBaselineService _baselineService;
    private readonly IUserMaintenanceGate _gate;
    private readonly ILogger<AccountReconciliationService> _logger;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="dbContextFactory">Factory for short-lived contexts with their own transactions.</param>
    /// <param name="baselineService">Baseline capture, called before every correction pass.</param>
    /// <param name="gate">Process-wide per-user maintenance gate.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountReconciliationService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        IAccountReconciliationBaselineService baselineService,
        IUserMaintenanceGate gate,
        ILogger<AccountReconciliationService> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _baselineService = baselineService ?? throw new ArgumentNullException(nameof(baselineService));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private enum CorrectionOutcome
    {
        Corrected,
        AccountMissing,
        TargetCurrentlyUnreadable,
        NonRepairableRowIdentity,
        DeferredAfterConflict
    }

    private readonly record struct CorrectionTarget(Guid AccountId, Guid? EntryId, bool HasTarget);

    private sealed class VerificationResult
    {
        public List<Guid> MissingAccounts { get; } = new();
        public List<Guid> CapturedEntriesOfExistingAccounts { get; } = new();
        public List<Guid> DivergentAccounts { get; } = new();
        public List<Guid> UnresolvedAccounts { get; } = new();

        public bool IsComplete
            => MissingAccounts.Count == 0
            && CapturedEntriesOfExistingAccounts.Count == 0
            && DivergentAccounts.Count == 0
            && UnresolvedAccounts.Count == 0;
    }

    /// <inheritdoc />
    public async Task<AccountReconciliationRunOutcome> RunAsync(Guid userId, IProgress<AccountReconciliationProgress>? progress = null, CancellationToken ct = default)
    {
        await using var lease = await _gate.AcquireAsync(userId, ct).ConfigureAwait(false);

        // catch up a missing bootstrap first: after a start failure between migration and
        // bootstrap the run would otherwise never exist (self-healing, idempotent)
        await _baselineService.EnsureBootstrapAsync(ct).ConfigureAwait(false);

        // Start or resume the run; completed runs are final.
        var startState = await SqliteRetry.ExecuteAsync(async () =>
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            var run = await db.AccountReconciliationRuns
                .SingleOrDefaultAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false);
            if (run == null)
            {
                return new StartState(null, 0, false, AccountReconciliationStatus.Completed, 0, 0, 0, 0);
            }
            if (run.Status == AccountReconciliationStatus.Completed)
            {
                return new StartState(run.Id, run.AttemptCount, false, run.Status, run.AccountCount, run.BalanceDeviationCount, run.AggregateDeviationCount, run.UnresolvedAccountCount);
            }
            run.Start();
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return new StartState(run.Id, run.AttemptCount, true, run.Status, 0, 0, 0, 0);
        }, _logger, "reconciliation start", ct).ConfigureAwait(false);

        if (!startState.Started)
        {
            return new AccountReconciliationRunOutcome(
                startState.RunId,
                startState.RunId == null ? null : startState.Status,
                null,
                startState.AttemptCount,
                startState.AccountCount,
                startState.BalanceDeviationCount,
                startState.AggregateDeviationCount,
                startState.UnresolvedAccountCount,
                Started: false);
        }

        var runId = startState.RunId!.Value;
        string? failureCode = null;
        var unresolvedTargetSeen = false;
        var converged = false;

        try
        {
            var divergentAccounts = new HashSet<Guid>();
            for (var pass = 1; pass <= MaxPasses && !converged; pass++)
            {
                ct.ThrowIfCancellationRequested();

                // step 3: capture every account without an entry; also resolves targets that became readable
                await _baselineService.EnsureCapturedAsync(userId, ct).ConfigureAwait(false);

                // step 4: correct captured entries and previously divergent accounts, one transaction per account
                var correctionSet = await LoadCorrectionSetAsync(runId, userId, divergentAccounts, ct).ConfigureAwait(false);
                divergentAccounts = new HashSet<Guid>();
                var processed = 0;
                var correctionPacingWork = Stopwatch.StartNew();
                foreach (var target in correctionSet)
                {
                    ct.ThrowIfCancellationRequested();
                    // cooperative pacing between two substantial account units, always outside any
                    // transaction: the correction scan of the next account starts only after a yield window
                    await AccountIntegrityScanPacing.PauseBetweenAccountsAfterWorkAsync(correctionPacingWork, ct).ConfigureAwait(false);
                    processed++;
                    if (!target.HasTarget)
                    {
                        unresolvedTargetSeen = true;
                        progress?.Report(new AccountReconciliationProgress(processed, correctionSet.Count));
                        continue;
                    }
                    CorrectionOutcome outcome;
                    try
                    {
                        outcome = await CorrectAccountAsync(userId, target.AccountId, target.EntryId, ct).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        failureCode ??= AccountReconciliationErrorClassifier.Classify(ex);
                        _logger.LogError("Reconciliation correction of account {AccountId} in run {RunId} failed with code {ErrorCode}", target.AccountId, runId, failureCode);
                        progress?.Report(new AccountReconciliationProgress(processed, correctionSet.Count));
                        continue;
                    }
                    if (outcome == CorrectionOutcome.TargetCurrentlyUnreadable)
                    {
                        unresolvedTargetSeen = true;
                    }
                    if (outcome == CorrectionOutcome.NonRepairableRowIdentity)
                    {
                        // E5: the row identity itself is corrupt — database damage, not a
                        // converging deviation; the run fails with the damage code
                        failureCode ??= AccountReconciliationErrorCodes.DatabaseDamaged;
                        _logger.LogError("Reconciliation correction of account {AccountId} in run {RunId} found an unreadable aggregate row identity (code {ErrorCode})", target.AccountId, runId, AccountReconciliationErrorCodes.DatabaseDamaged);
                    }
                    progress?.Report(new AccountReconciliationProgress(processed, correctionSet.Count));
                }

                // step 5: verification of exactly the accounts with a protocol entry
                var verification = await VerifyAsync(runId, userId, ct).ConfigureAwait(false);
                if (verification.IsComplete)
                {
                    converged = await TryFinalizeAsync(runId, userId, ct).ConfigureAwait(false);
                    if (!converged)
                    {
                        // completeness changed between verification and finalize: repeat
                        foreach (var accountId in verification.DivergentAccounts)
                        {
                            divergentAccounts.Add(accountId);
                        }
                    }
                }
                else
                {
                    foreach (var accountId in verification.DivergentAccounts)
                    {
                        divergentAccounts.Add(accountId);
                    }
                    if (verification.UnresolvedAccounts.Count > 0)
                    {
                        unresolvedTargetSeen = true;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw; // the run stays open (Running) and is continued by the next start
        }
        catch (Exception ex)
        {
            failureCode ??= AccountReconciliationErrorClassifier.Classify(ex);
            _logger.LogError("Reconciliation run {RunId} of user {UserId} failed with code {ErrorCode}", runId, userId, failureCode);
        }

        if (converged)
        {
            var completed = await LoadRunCountsAsync(runId, ct).ConfigureAwait(false);
            _logger.LogInformation("Reconciliation run {RunId} of user {UserId} completed with {AccountCount} accounts", runId, userId, completed.AccountCount);
            return new AccountReconciliationRunOutcome(
                runId, AccountReconciliationStatus.Completed, null, startState.AttemptCount,
                completed.AccountCount, completed.BalanceDeviationCount, completed.AggregateDeviationCount, completed.UnresolvedAccountCount,
                Started: true);
        }

        var code = failureCode ?? (unresolvedTargetSeen ? AccountReconciliationErrorCodes.TargetUnreadable : AccountReconciliationErrorCodes.Unexpected);
        RunCounts failureCounts = new(0, 0, 0, 0);
        await SqliteRetry.ExecuteAsync(async () =>
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            var run = await db.AccountReconciliationRuns.SingleOrDefaultAsync(r => r.Id == runId, ct).ConfigureAwait(false);
            if (run != null && run.Status != AccountReconciliationStatus.Completed)
            {
                // persist the counts gathered from the protocol entries instead of resetting them
                // to zero: the failure transparency (E4 "the task names the count") must survive
                // the failure, and the notification as well as the protocol summary read them here
                failureCounts = await ComputeEntryCountsAsync(db, runId, userId, ct).ConfigureAwait(false);
                run.Fail(code, failureCounts.AccountCount, failureCounts.BalanceDeviationCount,
                    failureCounts.AggregateDeviationCount, failureCounts.UnresolvedAccountCount);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
        }, _logger, "reconciliation failure persistence", ct).ConfigureAwait(false);

        return new AccountReconciliationRunOutcome(
            runId, AccountReconciliationStatus.Failed, code, startState.AttemptCount,
            failureCounts.AccountCount, failureCounts.BalanceDeviationCount, failureCounts.AggregateDeviationCount, failureCounts.UnresolvedAccountCount,
            Started: true);
    }

    private static async Task<RunCounts> ComputeEntryCountsAsync(AppDbContext db, Guid runId, Guid userId, CancellationToken ct)
    {
        var entries = await db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => e.RunId == runId)
            .Select(e => new { e.AccountId, e.Status, e.NewBalance, e.Difference, e.PreviousBalanceRaw, e.WrongAggregateCount, e.MissingAggregateCount, e.SurplusAggregateCount, e.UnreadableAggregateCount })
            .ToListAsync(ct).ConfigureAwait(false);
        var accountIds = (await db.Accounts.AsNoTracking()
            .Where(a => a.OwnerUserId == userId)
            .Select(a => a.Id)
            .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();

        var accountCount = entries.Count;
        var balanceDeviationCount = entries.Count(e =>
            (e.Difference.HasValue && e.Difference.Value != 0m) || e.PreviousBalanceRaw != null);
        var aggregateDeviationCount = entries.Sum(e =>
            e.WrongAggregateCount + e.MissingAggregateCount + e.SurplusAggregateCount + e.UnreadableAggregateCount);
        var unresolvedAccountCount = entries.Count(e =>
            e.Status == AccountReconciliationEntryStatus.Captured && !e.NewBalance.HasValue && accountIds.Contains(e.AccountId));
        return new RunCounts(accountCount, balanceDeviationCount, aggregateDeviationCount, unresolvedAccountCount);
    }

    private readonly record struct StartState(
        Guid? RunId,
        int AttemptCount,
        bool Started,
        AccountReconciliationStatus Status,
        int AccountCount,
        int BalanceDeviationCount,
        int AggregateDeviationCount,
        int UnresolvedAccountCount);

    private readonly record struct RunCounts(int AccountCount, int BalanceDeviationCount, int AggregateDeviationCount, int UnresolvedAccountCount);

    private async Task<RunCounts> LoadRunCountsAsync(Guid runId, CancellationToken ct)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var run = await db.AccountReconciliationRuns.AsNoTracking()
            .SingleAsync(r => r.Id == runId, ct).ConfigureAwait(false);
        return new RunCounts(run.AccountCount, run.BalanceDeviationCount, run.AggregateDeviationCount, run.UnresolvedAccountCount);
    }

    private async Task<List<CorrectionTarget>> LoadCorrectionSetAsync(Guid runId, Guid userId, HashSet<Guid> divergentAccounts, CancellationToken ct)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var entries = await db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => e.RunId == runId)
            .Select(e => new { e.Id, e.AccountId, e.Status, HasTarget = e.NewBalance != null })
            .ToListAsync(ct).ConfigureAwait(false);
        var accountIds = (await db.Accounts.AsNoTracking()
            .Where(a => a.OwnerUserId == userId)
            .Select(a => a.Id)
            .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();

        var result = new List<CorrectionTarget>();
        var included = new HashSet<Guid>();
        foreach (var entry in entries.OrderBy(e => e.AccountId))
        {
            if (entry.Status != AccountReconciliationEntryStatus.Captured || !accountIds.Contains(entry.AccountId))
            {
                continue;
            }
            result.Add(new CorrectionTarget(entry.AccountId, entry.Id, entry.HasTarget));
            included.Add(entry.AccountId);
        }
        // accounts that diverged in the verification although their entry is already final:
        // correct them again without touching the immutable protocol entry
        foreach (var accountId in divergentAccounts.OrderBy(id => id))
        {
            if (accountIds.Contains(accountId) && !included.Contains(accountId))
            {
                result.Add(new CorrectionTarget(accountId, null, true));
            }
        }
        return result;
    }

    /// <summary>
    /// Scan snapshot of one account taken inside a short deferred read transaction.
    /// </summary>
    /// <param name="AccountRow">Rohzeile des Kontos mit Namens- und Saldo-Snapshot.</param>
    /// <param name="Postings">Lesergebnis der Bankbuchungen des Kontos.</param>
    /// <param name="Aggregates">Lesergebnis der Aggregatzeilen des Kontos.</param>
    /// <value>Konsistenter Scan-Snapshot eines Kontos für die Korrekturanalyse.</value>
    private readonly record struct AccountScan(
        SqliteAccountRawReader.AccountRow AccountRow,
        SqliteAccountRawReader.PostingReadResult Postings,
        SqliteAccountRawReader.AggregateReadResult Aggregates);

    /// <summary>
    /// Reads one account in a short deferred read transaction. Deferred matters: the scan of a
    /// large account takes far longer than the correction write itself, and a write transaction
    /// (SQLite BEGIN IMMEDIATE, the EF default) would hold the database writer slot for the whole
    /// scan. Back-to-back correction transactions then starve concurrent writers for seconds —
    /// measured in the load test as write latencies of several seconds at twenty thousand postings
    /// per account. The deferred scan never takes the writer slot.
    /// </summary>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Den konsistenten Scan-Snapshot des Kontos oder null, wenn das Konto nicht vollständig gelesen werden kann.</returns>
    private async Task<AccountScan?> ScanAccountForCorrectionAsync(Guid accountId, CancellationToken ct)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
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
        return new AccountScan(accountRow.Value, postingsRead, aggregatesRead);
    }

    private async Task<CorrectionOutcome> CorrectAccountAsync(Guid userId, Guid accountId, Guid? entryId, CancellationToken ct)
    {
        return await SqliteRetry.ExecuteAsync(async () =>
        {
            // Optimistic correction: the scan runs in a deferred read transaction (no writer slot),
            // the write transaction afterwards is short and guarded. The guard re-reads only the
            // account row: every consistent posting write changes the carried-forward balance
            // atomically with the postings and aggregates, so an unchanged balance text proves that
            // no consistent write intervened since the scan. Concurrent direct manipulation is
            // database damage by definition and is caught by the verification pass, which re-enters
            // the account into the correction loop. On repeated conflicts the account is left for
            // the next pass instead of blocking writers behind a scan-length write transaction.
            for (var attempt = 0; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                var scan = await ScanAccountForCorrectionAsync(accountId, ct).ConfigureAwait(false);
                if (scan == null)
                {
                    return CorrectionOutcome.AccountMissing;
                }

                var postingsRead = scan.Value.Postings;
                if (postingsRead.HasUnreadable)
                {
                    // E4: no target computable — the account stays unchanged
                    return CorrectionOutcome.TargetCurrentlyUnreadable;
                }
                var targetBalance = AccountIntegrityComparer.ComputeTargetBalance(postingsRead.Postings);

                var aggregatesRead = scan.Value.Aggregates;

                // E5: a row whose identity is unreadable can never be targeted by an id-based UPDATE
                // or DELETE — with Guid.Empty the statement would silently match nothing and the run
                // would end in repeated ineffective correction passes. This is database damage, not a
                // repairable deviation: the account stays unchanged and the run fails with the damage
                // code; the way out is the backup restore or a set-based rebuild.
                if (aggregatesRead.UnreadableRows.Any(u => u.RowIdUnreadable))
                {
                    return CorrectionOutcome.NonRepairableRowIdentity;
                }

                var applied = await TryApplyCorrectionAsync(accountId, entryId, scan.Value, targetBalance, ct).ConfigureAwait(false);
                if (applied.HasValue)
                {
                    return applied.Value;
                }
                if (attempt >= 4)
                {
                    // five conflicts in a row: sustained concurrent writes on exactly this account.
                    // The account stays unchanged and is retried by the next correction pass instead
                    // of blocking writers behind a scan-length write transaction.
                    _logger.LogWarning("Reconciliation correction of account {AccountId} deferred after repeated concurrency conflicts", accountId);
                    return CorrectionOutcome.DeferredAfterConflict;
                }
                await Task.Delay(TimeSpan.FromMilliseconds(25 * (attempt + 1)), ct).ConfigureAwait(false);
            }
        }, _logger, "reconciliation correction", ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies the scan-derived corrections in one short write transaction guarded by the account
    /// row. Returns the correction outcome, or null when the guard detected a concurrent write
    /// and the scan has to be repeated.
    /// </summary>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="entryId">Eindeutige ID des Protokolleintrags.</param>
    /// <param name="scan">Unveränderlicher Scan-Snapshot des Kontos.</param>
    /// <param name="targetBalance">Aus den Buchungen berechneter Zielsaldo.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Das Korrekturergebnis oder null, wenn eine gleichzeitige Schreibung erkannt wurde.</returns>
    private async Task<CorrectionOutcome?> TryApplyCorrectionAsync(
        Guid accountId,
        Guid? entryId,
        AccountScan scan,
        decimal targetBalance,
        CancellationToken ct)
    {
        // The comparison is pure CPU work over the immutable scan snapshot. Keep it outside the
        // write transaction: the optimistic guard below still decides whether this snapshot may be
        // applied, while the writer slot is held only for the row writes themselves.
        var deviations = AccountIntegrityComparer.CompareAggregates(scan.Postings.Postings, scan.Aggregates.Rows);

        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);
        var conn = db.Database.GetDbConnection();
        var dbtx = tx.GetDbTransaction();

        // guard: exactly one row re-read inside the write transaction. An unchanged balance text
        // proves that no consistent write intervened since the scan, because consistent posting
        // writes always update the balance atomically with postings and aggregates.
        var guardRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        if (guardRow == null)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return CorrectionOutcome.AccountMissing;
        }
        if (!string.Equals(guardRow.Value.BalanceRaw, scan.AccountRow.BalanceRaw, StringComparison.Ordinal))
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return null;
        }

        decimal? appliedDelta;
        var balanceReadable = decimal.TryParse(scan.AccountRow.BalanceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var currentBalance);
        if (!balanceReadable)
        {
            // E3: replace the unreadable balance set-based with the target; the applied delta is unknown
            await ExecuteRawAsync(conn, dbtx,
                "UPDATE Accounts SET CurrentBalance = $balance, ModifiedUtc = $modified WHERE Id = $id",
                ct,
                ("$balance", targetBalance),
                ("$modified", DateTime.UtcNow),
                ("$id", SqliteAccountRawReader.GuidText(accountId))).ConfigureAwait(false);
            appliedDelta = null;
        }
        else
        {
            var delta = targetBalance - currentBalance;
            if (delta != 0m)
            {
                await ExecuteRawAsync(conn, dbtx,
                    "UPDATE Accounts SET CurrentBalance = $balance, ModifiedUtc = $modified WHERE Id = $id",
                    ct,
                    ("$balance", targetBalance),
                    ("$modified", DateTime.UtcNow),
                    ("$id", SqliteAccountRawReader.GuidText(accountId))).ConfigureAwait(false);
            }
            appliedDelta = delta;
        }

        // correct exactly the diverging aggregate rows, computed from the scan snapshot before
        // the writer slot was acquired
        foreach (var deviation in deviations)
        {
            switch (deviation.Kind)
            {
                case AggregateDeviationKind.WrongAmount when deviation.RowId.HasValue:
                    await ExecuteRawAsync(conn, dbtx,
                        "UPDATE PostingAggregates SET Amount = $amount, ModifiedUtc = $modified WHERE Id = $id",
                        ct,
                        ("$amount", deviation.NewAmount),
                        ("$modified", DateTime.UtcNow),
                        ("$id", SqliteAccountRawReader.GuidText(deviation.RowId.Value))).ConfigureAwait(false);
                    break;
                case AggregateDeviationKind.Surplus when deviation.RowId.HasValue:
                    await ExecuteRawAsync(conn, dbtx,
                        "DELETE FROM PostingAggregates WHERE Id = $id",
                        ct,
                        ("$id", SqliteAccountRawReader.GuidText(deviation.RowId.Value))).ConfigureAwait(false);
                    break;
                case AggregateDeviationKind.Missing:
                    {
                        var aggregate = new PostingAggregate(
                            PostingKind.Bank, accountId, null, null, null,
                            deviation.PeriodStart, deviation.Period, null, deviation.DateKind);
                        aggregate.Add(deviation.NewAmount);
                        db.PostingAggregates.Add(aggregate);
                        break;
                    }
                default:
                    break;
            }
        }

        // E2: unreadable rows are deleted by id; the correct values are reinserted through
        // the missing deviations computed from the postings
        foreach (var unreadable in scan.Aggregates.UnreadableRows)
        {
            await ExecuteRawAsync(conn, dbtx,
                "DELETE FROM PostingAggregates WHERE Id = $id",
                ct,
                ("$id", SqliteAccountRawReader.GuidText(unreadable.RowId))).ConfigureAwait(false);
        }

        if (entryId.HasValue)
        {
            var entry = await db.AccountReconciliationEntries
                .SingleOrDefaultAsync(e => e.Id == entryId.Value, ct).ConfigureAwait(false);
            if (entry != null && entry.Status == AccountReconciliationEntryStatus.Captured)
            {
                entry.Complete(appliedDelta);
            }
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return CorrectionOutcome.Corrected;
    }

    private async Task<VerificationResult> VerifyAsync(Guid runId, Guid userId, CancellationToken ct)
    {
        List<(Guid EntryId, Guid AccountId, AccountReconciliationEntryStatus Status)> entries;
        HashSet<Guid> accountIds;
        await using (var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false))
        {
            var entryRows = await db.AccountReconciliationEntries.AsNoTracking()
                .Where(e => e.RunId == runId)
                .Select(e => new { e.Id, e.AccountId, e.Status })
                .ToListAsync(ct).ConfigureAwait(false);
            entries = entryRows.Select(e => (e.Id, e.AccountId, e.Status)).ToList();
            accountIds = (await db.Accounts.AsNoTracking()
                .Where(a => a.OwnerUserId == userId)
                .Select(a => a.Id)
                .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();
        }

        var result = new VerificationResult();
        var entryAccounts = entries.Select(e => e.AccountId).ToHashSet();
        result.MissingAccounts.AddRange(accountIds.Where(id => !entryAccounts.Contains(id)).OrderBy(id => id));
        result.CapturedEntriesOfExistingAccounts.AddRange(
            entries.Where(e => e.Status == AccountReconciliationEntryStatus.Captured && accountIds.Contains(e.AccountId))
                .Select(e => e.AccountId)
                .OrderBy(id => id));

        var verificationPacingWork = Stopwatch.StartNew();
        foreach (var accountId in entryAccounts.Where(accountIds.Contains).OrderBy(id => id))
        {
            ct.ThrowIfCancellationRequested();
            // cooperative pacing between two substantial account scans, always outside any transaction:
            // the verification is the longest gapless scan phase of the run, so it yields deliberately
            await AccountIntegrityScanPacing.PauseBetweenAccountsAfterWorkAsync(verificationPacingWork, ct).ConfigureAwait(false);
            // One short deferred read transaction per account: a consistent view without blocking
            // writers. The transaction must be opened explicitly as deferred on the raw connection:
            // Microsoft.Data.Sqlite (and therefore EF Core's BeginTransactionAsync) starts
            // transactions as BEGIN IMMEDIATE by default, which acquires the database write lock for
            // the whole scan duration even though the verification never writes, starving concurrent
            // writers. BEGIN DEFERRED never takes the write lock for pure reads, so in WAL mode
            // writers proceed undisturbed while the scan keeps its consistent snapshot.
            await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            var conn = db.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(ct).ConfigureAwait(false);
            }
            await using var tx = ((Microsoft.Data.Sqlite.SqliteConnection)conn).BeginTransaction(deferred: true);
            var dbtx = (System.Data.Common.DbTransaction)tx;

            var accountRow = await SqliteAccountRawReader.ReadAccountAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
            var postingsRead = await SqliteAccountRawReader.ReadPostingsAsync(conn, dbtx, accountId, ct, AccountIntegrityScanPacing.BatchRows, AccountIntegrityScanPacing.BatchDelayMilliseconds).ConfigureAwait(false);
            var aggregatesRead = await SqliteAccountRawReader.ReadAggregatesAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
            await tx.RollbackAsync(ct).ConfigureAwait(false);

            if (accountRow == null)
            {
                continue; // deleted concurrently — the final transaction marks the entry
            }
            if (postingsRead.HasUnreadable)
            {
                result.UnresolvedAccounts.Add(accountId);
                continue;
            }
            var targetBalance = AccountIntegrityComparer.ComputeTargetBalance(postingsRead.Postings);
            var balanceReadable = decimal.TryParse(accountRow.Value.BalanceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var currentBalance);
            var deviations = AccountIntegrityComparer.CompareAggregates(postingsRead.Postings, aggregatesRead.Rows);
            var consistent = balanceReadable
                && currentBalance == targetBalance
                && deviations.Count == 0
                && aggregatesRead.UnreadableRows.Count == 0;
            if (!consistent)
            {
                result.DivergentAccounts.Add(accountId);
            }
        }
        return result;
    }

    private async Task<bool> TryFinalizeAsync(Guid runId, Guid userId, CancellationToken ct)
    {
        return await SqliteRetry.ExecuteAsync(async () =>
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct).ConfigureAwait(false);

            var run = await db.AccountReconciliationRuns
                .SingleOrDefaultAsync(r => r.Id == runId, ct).ConfigureAwait(false);
            if (run == null || run.Status == AccountReconciliationStatus.Completed)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                return run != null && run.Status == AccountReconciliationStatus.Completed;
            }

            var entries = await db.AccountReconciliationEntries
                .Where(e => e.RunId == runId)
                .ToListAsync(ct).ConfigureAwait(false);
            var accountIds = (await db.Accounts.AsNoTracking()
                .Where(a => a.OwnerUserId == userId)
                .Select(a => a.Id)
                .ToListAsync(ct).ConfigureAwait(false)).ToHashSet();

            // completeness guard inside the final transaction: no existing account without an
            // entry and no captured entry of an existing account may remain
            var entryAccounts = entries.Select(e => e.AccountId).ToHashSet();
            var missing = accountIds.Any(id => !entryAccounts.Contains(id));
            var capturedOfExisting = entries.Any(e => e.Status == AccountReconciliationEntryStatus.Captured && accountIds.Contains(e.AccountId));
            if (missing || capturedOfExisting)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                return false;
            }

            foreach (var entry in entries.Where(e => e.Status == AccountReconciliationEntryStatus.Captured && !accountIds.Contains(e.AccountId)))
            {
                entry.MarkAccountRemoved();
            }

            var accountCount = entries.Count;
            var balanceDeviationCount = entries.Count(e =>
                (e.Difference.HasValue && e.Difference.Value != 0m) || e.PreviousBalanceRaw != null);
            var aggregateDeviationCount = entries.Sum(e =>
                e.WrongAggregateCount + e.MissingAggregateCount + e.SurplusAggregateCount + e.UnreadableAggregateCount);
            var unresolvedAccountCount = entries.Count(e =>
                e.Status == AccountReconciliationEntryStatus.Captured && !e.NewBalance.HasValue && accountIds.Contains(e.AccountId));

            run.Complete(accountCount, balanceDeviationCount, aggregateDeviationCount, unresolvedAccountCount);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
            return true;
        }, _logger, "reconciliation finalize", ct).ConfigureAwait(false);
    }

    private static async Task ExecuteRawAsync(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction tx, string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            SqliteAccountRawReader.AddParam(cmd, name, value);
        }
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<AccountReconciliationRun?> GetRunAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AccountReconciliationRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AccountReconciliationEntry> Entries, int TotalCount)> GetEntriesAsync(Guid userId, int skip, int take, CancellationToken ct = default)
    {
        if (skip < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skip), skip, "Skip must be zero or positive.");
        }
        if (take < 1 || take > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(take), take, "Take must be between 1 and 200.");
        }
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var query = db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => e.OwnerUserId == userId);
        var total = await query.CountAsync(ct).ConfigureAwait(false);
        // accounts with deviations first, then by account name for a stable order
        var entries = await query
            .OrderByDescending(e => (e.Difference != null && e.Difference != 0m) || e.PreviousBalanceRaw != null
                || e.WrongAggregateCount + e.MissingAggregateCount + e.SurplusAggregateCount + e.UnreadableAggregateCount > 0)
            .ThenBy(e => e.AccountName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct).ConfigureAwait(false);
        return (entries, total);
    }

    /// <inheritdoc />
    public async Task<AccountReconciliationEntry?> GetEntryAsync(Guid userId, Guid entryId, CancellationToken ct = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AccountReconciliationEntries.AsNoTracking()
            .SingleOrDefaultAsync(e => e.OwnerUserId == userId && e.Id == entryId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> EntryExistsAsync(Guid userId, Guid entryId, CancellationToken ct = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AccountReconciliationEntries.AsNoTracking()
            .AnyAsync(e => e.OwnerUserId == userId && e.Id == entryId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(Guid userId, Guid entryId, CancellationToken ct = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await db.AccountReconciliationAggregateEntries.AsNoTracking()
            .Where(d => d.OwnerUserId == userId && d.EntryId == entryId)
            .OrderBy(d => d.DateKind)
            .ThenBy(d => d.Period)
            .ThenBy(d => d.PeriodStart)
            .ToListAsync(ct).ConfigureAwait(false);
    }
}
