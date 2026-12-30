using System.Diagnostics;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Cooperative pacing constants of the one-time account reconciliation scans. The values deliberately
/// combine two different reader-free windows: short pauses inside a posting stream lower the CPU/IO
/// duty cycle of the scan monolith, while the longer pause between two account units closes every
/// read snapshot regularly so WAL checkpointing and interactive readers get substantial windows.
/// They shape only the wall-clock schedule; every scan still reads the complete posting stock.
/// </summary>
internal static class AccountIntegrityScanPacing
{
    /// <summary>Rows read between two cooperative in-stream pauses.</summary>
    internal const int BatchRows = 500;

    /// <summary>Duration of one cooperative in-stream pause in milliseconds.</summary>
    internal const int BatchDelayMilliseconds = 20;

    /// <summary>Reader-free pause between two substantial account units of a reconciliation phase.</summary>
    /// <value>Pause zwischen zwei substantiellen Kontoeinheiten.</value>
    internal static readonly TimeSpan InterAccountDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// Minimum account-unit work after which an inter-account pause is worthwhile. Accounts below
    /// one in-stream batch finish in milliseconds; inserting a fixed pause there would slow small
    /// installations and tests without creating any additional scheduler or checkpointing benefit.
    /// Once the accumulated scan/correction work since the last pause crosses this threshold the
    /// full <see cref="InterAccountDelay"/> is taken before the next account.
    /// </summary>
    /// <value>Arbeitsschwelle, ab der eine Kontoeinheit eine Pause auslöst.</value>
    internal static readonly TimeSpan InterAccountWorkThreshold = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Pauses between two account units. Callers must invoke this method only outside transactions.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The delay task.</returns>
    internal static Task PauseBetweenAccountsAsync(CancellationToken ct)
        => Task.Delay(InterAccountDelay, ct);

    /// <summary>
    /// Pauses before the next account unit when the work since the last reader-free window has
    /// become substantial. The caller owns <paramref name="workSinceLastPause"/> and starts it at
    /// the beginning of a phase; the method restarts it after every taken pause, so pause time itself
    /// is not counted as work. The decision changes only when a pause is inserted, never what is scanned.
    /// </summary>
    /// <param name="workSinceLastPause">Running stopwatch of account-unit work since the last pause.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the inter-account pause was taken.</returns>
    internal static async Task<bool> PauseBetweenAccountsAfterWorkAsync(Stopwatch workSinceLastPause, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workSinceLastPause);
        if (workSinceLastPause.Elapsed < InterAccountWorkThreshold)
        {
            return false;
        }
        await PauseBetweenAccountsAsync(ct).ConfigureAwait(false);
        workSinceLastPause.Restart();
        return true;
    }
}
