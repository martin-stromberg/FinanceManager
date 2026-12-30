using Microsoft.Extensions.Options;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Validated configuration of the account integrity monitor and its watchdog
/// (section <c>Workers:AccountIntegrityMonitor</c>). The pass time limit and the watchdog
/// interval are deliberately derived from the stall tolerance instead of being configurable:
/// time limit of one pass including the second measurement = 2/3 of the tolerance,
/// watchdog interval = 1/3 of the tolerance, capped at 300 seconds. The 24-hour repetition
/// rule of notifications is a fixed constant of the notifiers, not a configuration value.
/// </summary>
public sealed class AccountIntegrityMonitorOptions
{
    /// <summary>
    /// Configuration section name in <c>appsettings.json</c>.
    /// </summary>
    public const string SectionName = "Workers:AccountIntegrityMonitor";

    /// <summary>
    /// Enables monitor and watchdog. Disabled in tests that are unrelated to the monitor;
    /// a disabled monitor is logged as a warning at startup.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Delay in seconds before the first integrity pass after the application start.
    /// Must be zero or positive.
    /// </summary>
    public int InitialDelaySeconds { get; set; } = 120;

    /// <summary>
    /// Interval in seconds between the scheduled starts of two consecutive passes.
    /// Must be positive.
    /// </summary>
    public int IntervalSeconds { get; set; } = 3600;

    /// <summary>
    /// Delay in seconds between the first and the confirming second measurement.
    /// Must be positive and smaller than the derived pass time limit.
    /// </summary>
    public int ConfirmationDelaySeconds { get; set; } = 60;

    /// <summary>
    /// Tolerance in seconds added to the interval before a missing pass is treated as a
    /// monitor failure. Must be positive.
    /// </summary>
    public int StallToleranceSeconds { get; set; } = 900;

    /// <summary>
    /// Derived time limit of one pass including the confirming second measurement:
    /// two thirds of the stall tolerance.
    /// </summary>
    /// <value>Abgeleitetes Zeitlimit eines Monitor-Durchlaufs.</value>
    public TimeSpan PassTimeLimit => TimeSpan.FromSeconds(StallToleranceSeconds * 2.0 / 3.0);

    /// <summary>
    /// Derived watchdog check interval: one third of the stall tolerance, capped at 300 seconds.
    /// </summary>
    /// <value>Abgeleitetes Prüfintervall des Watchdogs.</value>
    public TimeSpan WatchdogInterval => TimeSpan.FromSeconds(Math.Min(StallToleranceSeconds / 3.0, 300.0));

    /// <summary>
    /// Derived age of the last successful pass after which the watchdog raises the failure alarm:
    /// interval plus stall tolerance.
    /// </summary>
    /// <remarks>Die Ableitung verwendet <c>StallToleranceSeconds</c> als konfigurierte Stillstandstoleranz. <![CDATA[<param name="StallToleranceSeconds">Konfigurierte Stillstandstoleranz in Sekunden.</param>]]></remarks>
    /// <value>Abgeleitetes Alter des letzten Erfolgslaufs, ab dem ein Stillstand gemeldet wird.</value>
    public TimeSpan StallThreshold => TimeSpan.FromSeconds(IntervalSeconds + StallToleranceSeconds);
}

/// <summary>
/// Startup validation of <see cref="AccountIntegrityMonitorOptions"/>: the initial delay must be
/// zero or positive, all other values positive, and the confirmation delay must be smaller than
/// the derived pass time limit so the second measurement fits into one pass.
/// </summary>
public sealed class AccountIntegrityMonitorOptionsValidator : IValidateOptions<AccountIntegrityMonitorOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AccountIntegrityMonitorOptions options)
    {
        var errors = new List<string>();
        if (options.InitialDelaySeconds < 0)
        {
            errors.Add($"{AccountIntegrityMonitorOptions.SectionName}:InitialDelaySeconds must be zero or positive, but is {options.InitialDelaySeconds}.");
        }
        if (options.IntervalSeconds <= 0)
        {
            errors.Add($"{AccountIntegrityMonitorOptions.SectionName}:IntervalSeconds must be positive, but is {options.IntervalSeconds}.");
        }
        if (options.ConfirmationDelaySeconds <= 0)
        {
            errors.Add($"{AccountIntegrityMonitorOptions.SectionName}:ConfirmationDelaySeconds must be positive, but is {options.ConfirmationDelaySeconds}.");
        }
        if (options.StallToleranceSeconds <= 0)
        {
            errors.Add($"{AccountIntegrityMonitorOptions.SectionName}:StallToleranceSeconds must be positive, but is {options.StallToleranceSeconds}.");
        }
        if (errors.Count == 0 && options.ConfirmationDelaySeconds >= options.PassTimeLimit.TotalSeconds)
        {
            errors.Add($"{AccountIntegrityMonitorOptions.SectionName}:ConfirmationDelaySeconds ({options.ConfirmationDelaySeconds}) must be smaller than the derived pass time limit ({options.PassTimeLimit.TotalSeconds} s).");
        }
        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
