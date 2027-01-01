namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Process-wide singleton holding the observable runtime state of the
/// <see cref="AccountIntegrityMonitor"/> for the <see cref="AccountIntegrityMonitorWatchdog"/>:
/// when the monitor service started and when the last fully successful pass finished.
/// The watchdog cannot rely on the monitor itself to report a failure — a hanging monitor
/// cannot report its own failure — so it observes these timestamps independently.
/// All members are thread-safe.
/// </summary>
public sealed class AccountIntegrityMonitorState
{
    private readonly object _sync = new();
    private DateTime? _serviceStartedUtc;
    private DateTime? _lastCompletedUtc;

    /// <summary>
    /// UTC time when the monitor service started its execution loop; null until then.
    /// </summary>
    public DateTime? ServiceStartedUtc
    {
        get { lock (_sync) { return _serviceStartedUtc; } }
    }

    /// <summary>
    /// UTC time when the last fully successful pass finished; null until the first successful pass.
    /// A pass that deferred users too often, hit its time limit or failed for any user is not
    /// successful and does not update this timestamp.
    /// </summary>
    public DateTime? LastCompletedUtc
    {
        get { lock (_sync) { return _lastCompletedUtc; } }
    }

    /// <summary>
    /// Reference timestamp for the watchdog stall detection: the last successful pass when present,
    /// otherwise the service start. Null when the monitor never started.
    /// </summary>
    public DateTime? LastActivityUtc
    {
        get { lock (_sync) { return _lastCompletedUtc ?? _serviceStartedUtc; } }
    }

    /// <summary>
    /// Records the start of the monitor execution loop. Later calls only refresh the timestamp
    /// when no start was recorded yet; the first start remains the reference for stall detection.
    /// </summary>
    /// <param name="utcNow">Current UTC time.</param>
    /// <returns>The result.</returns>
    public void RecordServiceStart(DateTime utcNow)
    {
        lock (_sync)
        {
            _serviceStartedUtc ??= utcNow;
        }
    }

    /// <summary>
    /// Records the completion of a fully successful pass.
    /// </summary>
    /// <param name="utcNow">Current UTC time.</param>
    /// <returns>The result.</returns>
    public void RecordSuccessfulPass(DateTime utcNow)
    {
        lock (_sync)
        {
            _lastCompletedUtc = utcNow;
        }
    }
}
