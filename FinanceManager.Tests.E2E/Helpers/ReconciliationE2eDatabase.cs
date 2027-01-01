using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// State-based database probes for the reconciliation lifecycle E2E tests. The probes supplement the
/// real browser flow: they are used to wait for the asynchronous server-side run state and to verify
/// ownership/correction invariants which are intentionally not all visible in the UI.
/// </summary>
internal static class ReconciliationE2eDatabase
{
    /// <summary>
    /// Creates a short-lived context against the E2E SQLite file. Pooling is disabled so probes do not
    /// keep file handles alive across hard server restarts.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <returns>Einen kurzlebigen, nicht gepoolten Kontext für die E2E-Datenbank.</returns>
    public static AppDbContext CreateContext(string databasePath)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={databasePath};Pooling=False")
            .Options;
        return new AppDbContext(options);
    }

    /// <summary>
    /// Polls a database predicate until it returns true. SQLite "database is locked" and schema races
    /// during the upgrade are retried; every other exception escapes so genuine defects do not turn
    /// into timeouts.
    /// </summary>
    /// <param name="probe">Asynchrone Prüfung, die wiederholt ausgeführt wird.</param>
    /// <param name="timeout">Maximale Wartezeit der Prüfung.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>True, wenn die Prüfung innerhalb des Zeitlimits erfolgreich war; sonst false.</returns>
    public static async Task<bool> WaitForAsync(Func<Task<bool>> probe, TimeSpan timeout, CancellationToken ct = default)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (await probe().ConfigureAwait(false))
                {
                    return true;
                }
            }
            catch (SqliteException ex) when (IsTransientStartupOrLockingError(ex))
            {
                // The upgrade/recovery and the probe compete briefly for the same SQLite file.
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("no such table", StringComparison.OrdinalIgnoreCase))
            {
                // Very early upgrade phase before the feature tables exist.
            }

            await Task.Delay(100, ct).ConfigureAwait(false);
        }
        return false;
    }

    /// <summary>
    /// Loads the current run of one owner, or null when it does not exist yet.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="ownerUserId">Eindeutige ID des besitzenden Benutzers.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Den aktuellen Reconciliation-Lauf des Besitzers oder null.</returns>
    public static async Task<AccountReconciliationRun?> GetRunAsync(string databasePath, Guid ownerUserId, CancellationToken ct = default)
    {
        await using var db = CreateContext(databasePath);
        return await db.AccountReconciliationRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.OwnerUserId == ownerUserId, ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Waits until the run of one owner satisfies the supplied state predicate and returns the last state.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="ownerUserId">Eindeutige ID des besitzenden Benutzers.</param>
    /// <param name="predicate">Zustandsprüfung, die der Lauf erfüllen muss.</param>
    /// <param name="timeout">Maximale Wartezeit der Prüfung.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Den zuletzt gelesenen Lauf, der die Zustandsprüfung erfüllt.</returns>
    public static async Task<AccountReconciliationRun> WaitForRunAsync(
        string databasePath,
        Guid ownerUserId,
        Func<AccountReconciliationRun, bool> predicate,
        TimeSpan timeout,
        CancellationToken ct = default)
    {
        AccountReconciliationRun? last = null;
        var found = await WaitForAsync(async () =>
        {
            last = await GetRunAsync(databasePath, ownerUserId, ct).ConfigureAwait(false);
            return last != null && predicate(last);
        }, timeout, ct).ConfigureAwait(false);

        if (!found || last == null)
        {
            throw new TimeoutException($"Reconciliation run of user {ownerUserId} did not reach the expected state within {timeout}. Last state: {Describe(last)}");
        }
        return last;
    }

    /// <summary>
    /// Loads all protocol entries of a run ordered deterministically.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="runId">Eindeutige ID des Reconciliation-Laufs.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die deterministisch sortierten Protokolleinträge des Laufs.</returns>
    public static async Task<List<AccountReconciliationEntry>> GetEntriesAsync(string databasePath, Guid runId, CancellationToken ct = default)
    {
        await using var db = CreateContext(databasePath);
        return await db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => e.RunId == runId)
            .OrderBy(e => e.AccountName)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Loads all aggregate detail rows of one protocol entry.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="entryId">Eindeutige ID des Protokolleintrags.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die Aggregatdetailzeilen des Protokolleintrags.</returns>
    public static async Task<List<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(string databasePath, Guid entryId, CancellationToken ct = default)
    {
        await using var db = CreateContext(databasePath);
        return await db.AccountReconciliationAggregateEntries.AsNoTracking()
            .Where(e => e.EntryId == entryId)
            .OrderBy(e => e.PeriodStart)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Finds one active notification of an owner by trigger-key prefix.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="ownerUserId">Eindeutige ID des besitzenden Benutzers.</param>
    /// <param name="triggerPrefix">Präfix des technischen Benachrichtigungs-Triggers.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die gefundene aktive Benachrichtigung oder null.</returns>
    public static async Task<Notification?> GetNotificationAsync(string databasePath, Guid ownerUserId, string triggerPrefix, CancellationToken ct = default)
    {
        await using var db = CreateContext(databasePath);
        return await db.Notifications.AsNoTracking()
            .Where(n => n.OwnerUserId == ownerUserId && n.TriggerEventKey != null && n.TriggerEventKey.StartsWith(triggerPrefix))
            .OrderByDescending(n => n.CreatedUtc)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Loads all active reconciliation notifications of an owner.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="ownerUserId">Eindeutige ID des besitzenden Benutzers.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Alle aktiven Reconciliation-Benachrichtigungen des Besitzers.</returns>
    public static async Task<List<Notification>> GetReconciliationNotificationsAsync(string databasePath, Guid ownerUserId, CancellationToken ct = default)
    {
        await using var db = CreateContext(databasePath);
        return await db.Notifications.AsNoTracking()
            .Where(n => n.OwnerUserId == ownerUserId && n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:"))
            .OrderByDescending(n => n.CreatedUtc)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Waits for one reconciliation result notification of the owner.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="ownerUserId">Eindeutige ID des besitzenden Benutzers.</param>
    /// <param name="timeout">Maximale Wartezeit der Prüfung.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die erste eingetroffene Reconciliation-Ergebnisbenachrichtigung.</returns>
    public static async Task<Notification> WaitForNotificationAsync(string databasePath, Guid ownerUserId, TimeSpan timeout, CancellationToken ct = default)
    {
        Notification? last = null;
        var found = await WaitForAsync(async () =>
        {
            last = await GetNotificationAsync(databasePath, ownerUserId, "account-reconciliation:", ct).ConfigureAwait(false);
            return last != null;
        }, timeout, ct).ConfigureAwait(false);
        if (!found || last == null)
        {
            throw new TimeoutException($"Reconciliation notification of user {ownerUserId} did not appear within {timeout}.");
        }
        return last;
    }

    /// <summary>
    /// Executes a scalar integer query with ordinal parameters.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="sql">Auszuführende skalare SQL-Abfrage.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <param name="parameters">Ordinale Parameter der SQL-Abfrage.</param>
    /// <returns>Den skalaren Zählergebniswert der SQL-Abfrage.</returns>
    public static async Task<long> CountAsync(string databasePath, string sql, CancellationToken ct = default, params object[] parameters)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        for (var index = 0; index < parameters.Length; index++)
        {
            var p = command.CreateParameter();
            p.ParameterName = $"$p{index}";
            p.Value = parameters[index];
            command.Parameters.Add(p);
        }
        var value = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Returns a compact state description for timeout diagnostics.
    /// </summary>
    /// <param name="run">Zu beschreibender Reconciliation-Lauf.</param>
    /// <returns>Eine kompakte textuelle Zustandsbeschreibung für Timeouts.</returns>
    public static string Describe(AccountReconciliationRun? run)
        => run == null
            ? "<no run>"
            : $"Status={run.Status}, Attempts={run.AttemptCount}, Accounts={run.AccountCount}, Error={run.LastErrorCode ?? "<null>"}";

    private static bool IsTransientStartupOrLockingError(SqliteException ex)
        => ex.Message.Contains("database is locked", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("no such table", StringComparison.OrdinalIgnoreCase);
}
