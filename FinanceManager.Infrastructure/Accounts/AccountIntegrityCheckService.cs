using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FinanceManager.Application.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Read-only integrity check used by the monitor. For every account of the user a short deferred
/// read transaction reads the raw values, compares raw bank postings (the canonical truth)
/// against the bank posting aggregates and the carried-forward balance with the shared
/// <see cref="AccountIntegrityComparer"/> and reports divergences — without ever writing.
/// Unreadable values produce findings with a null balance difference, never zero. Every account
/// is scanned on every pass: there is no cached skip state, so any later database write —
/// including direct manipulation — is observed by the next scan.
/// </summary>
public sealed class AccountIntegrityCheckService : IAccountIntegrityCheckService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly ILogger<AccountIntegrityCheckService> _logger;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="dbContextFactory">Factory for short-lived contexts.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountIntegrityCheckService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        ILogger<AccountIntegrityCheckService> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AccountIntegrityFinding>> CheckUserAsync(Guid userId, CancellationToken ct = default)
    {
        List<(Guid Id, string Name)> accounts;
        await using (var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false))
        {
            accounts = await db.Accounts.AsNoTracking()
                .Where(a => a.OwnerUserId == userId)
                .OrderBy(a => a.Id)
                .Select(a => new ValueTuple<Guid, string>(a.Id, a.Name))
                .ToListAsync(ct).ConfigureAwait(false);
        }

        var findings = new List<AccountIntegrityFinding>();
        foreach (var (accountId, accountName) in accounts)
        {
            ct.ThrowIfCancellationRequested();
            // Cooperative pacing between two account scans, always outside any transaction: the
            // strictly back-to-back scan chain of a pass saturates the read path for its whole
            // duration and inflates the latency of concurrent interactive work, so the background
            // check yields a reader-free window per account. Every account is still fully
            // scanned on every pass — the pacing only stretches the pass over wall-clock time.
            await Task.Delay(TimeSpan.FromMilliseconds(100), ct).ConfigureAwait(false);
            var finding = await CheckAccountAsync(accountId, accountName, ct).ConfigureAwait(false);
            if (finding != null)
            {
                findings.Add(finding);
            }
        }
        return findings;
    }

    private async Task<AccountIntegrityFinding?> CheckAccountAsync(Guid accountId, string accountName, CancellationToken ct)
    {
        // One short deferred read transaction per account: consistent view, no write blocking.
        // The transaction must be opened explicitly as deferred: Microsoft.Data.Sqlite starts
        // transactions as BEGIN IMMEDIATE by default, which acquires the database write lock for
        // the whole scan duration even though the check never writes, starving concurrent bookings
        // behind the back-to-back scan transactions of a pass (measured write latencies of several
        // hundred milliseconds). BEGIN DEFERRED never takes the write lock for pure reads, so in
        // WAL mode writers proceed undisturbed while the scan keeps its consistent snapshot.
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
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
            return null; // deleted concurrently — nothing to report
        }

        var postingsRead = await SqliteAccountRawReader.ReadPostingsAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        var aggregatesRead = await SqliteAccountRawReader.ReadAggregatesAsync(conn, dbtx, accountId, ct).ConfigureAwait(false);
        await tx.RollbackAsync(ct).ConfigureAwait(false);

        var balanceReadable = decimal.TryParse(accountRow.Value.BalanceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var currentBalance);
        decimal? balanceDifference = null;
        IReadOnlyList<AccountIntegrityComparer.Deviation> deviations = Array.Empty<AccountIntegrityComparer.Deviation>();
        var fingerprint = new StringBuilder();
        fingerprint.Append(accountId.ToString("N"));

        if (postingsRead.HasUnreadable)
        {
            // no canonical truth — report as unreadable finding
            fingerprint.Append("|postings-unreadable");
        }
        else
        {
            var targetBalance = AccountIntegrityComparer.ComputeTargetBalance(postingsRead.Postings);
            deviations = AccountIntegrityComparer.CompareAggregates(postingsRead.Postings, aggregatesRead.Rows);
            if (balanceReadable)
            {
                balanceDifference = targetBalance - currentBalance;
                fingerprint.Append('|').Append(balanceDifference.Value.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                fingerprint.Append("|balance-unreadable");
            }
        }

        foreach (var deviation in deviations)
        {
            fingerprint.Append('|')
                .Append((int)deviation.DateKind).Append(';')
                .Append((int)deviation.Period).Append(';')
                .Append(deviation.PeriodStart.Ticks).Append(';')
                .Append((int)deviation.Kind).Append(';')
                .Append(deviation.PreviousAmount?.ToString(CultureInfo.InvariantCulture) ?? "-").Append(';')
                .Append(deviation.NewAmount.ToString(CultureInfo.InvariantCulture));
        }
        var divergingPeriodCount = deviations.Count + aggregatesRead.UnreadableRows.Count;
        foreach (var unreadable in aggregatesRead.UnreadableRows)
        {
            fingerprint.Append("|unreadable-row;").Append(unreadable.RowId.ToString("N"));
        }

        var diverges = postingsRead.HasUnreadable
            || !balanceReadable
            || (balanceDifference.HasValue && balanceDifference.Value != 0m)
            || divergingPeriodCount > 0;
        if (!diverges)
        {
            return null;
        }

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint.ToString()))).ToLowerInvariant();
        _logger.LogInformation("Integrity finding for account {AccountId}: balance difference flag {HasBalanceDifference}, {PeriodCount} diverging period values", accountId, balanceDifference.HasValue, divergingPeriodCount);
        return new AccountIntegrityFinding(accountId, accountName, balanceDifference, divergingPeriodCount, hash);
    }
}
