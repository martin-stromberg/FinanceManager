using FinanceManager.Web.Services.Accounts;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountIntegrityMonitorOptionsValidator"/> and the documented defaults of
/// the <c>Workers:AccountIntegrityMonitor</c> section in the productive
/// <c>appsettings.json</c>: non-negative initial delay, positive intervals, the confirmation
/// delay below the derived pass time limit, and the derived watchdog values.
/// </summary>
public sealed class AccountIntegrityMonitorOptionsTests
{
    private static readonly AccountIntegrityMonitorOptionsValidator Validator = new();

    private static AccountIntegrityMonitorOptions Valid() => new()
    {
        Enabled = true,
        InitialDelaySeconds = 120,
        IntervalSeconds = 3600,
        ConfirmationDelaySeconds = 60,
        StallToleranceSeconds = 900
    };

    /// <summary>
    /// The documented standard configuration passes validation, and the derived values match
    /// the design: pass time limit 2/3 of the tolerance, watchdog interval 1/3 capped at 300 s,
    /// stall alarm after interval plus tolerance.
    /// </summary>
    [Fact]
    public void Validate_ShouldSucceed_WhenConfigurationIsStandard()
    {
        var options = Valid();
        Assert.True(Validator.Validate(null, options).Succeeded);
        Assert.Equal(TimeSpan.FromSeconds(600), options.PassTimeLimit);
        Assert.Equal(TimeSpan.FromSeconds(300), options.WatchdogInterval);
        Assert.Equal(TimeSpan.FromSeconds(4500), options.StallThreshold);
    }

    /// <summary>
    /// Invalid intervals are rejected with a naming error message each.
    /// </summary>
    /// <param name="initialDelay">Anfangsverzögerung des Integritätsmonitors in Sekunden.</param>
    /// <param name="interval">Prüfintervall des Integritätsmonitors in Sekunden.</param>
    /// <param name="confirmationDelay">Verzögerung in Sekunden bis zur bestätigenden Zweitmessung.</param>
    /// <param name="stallTolerance">Zulässige Stillstandstoleranz in Sekunden.</param>
    [Theory]
    [InlineData(-1, 3600, 60, 900)]
    [InlineData(120, 0, 60, 900)]
    [InlineData(120, 3600, 0, 900)]
    [InlineData(120, 3600, 60, 0)]
    public void Validate_ShouldFail_WhenIntervalsAreInvalid(int initialDelay, int interval, int confirmationDelay, int stallTolerance)
    {
        var options = new AccountIntegrityMonitorOptions
        {
            InitialDelaySeconds = initialDelay,
            IntervalSeconds = interval,
            ConfirmationDelaySeconds = confirmationDelay,
            StallToleranceSeconds = stallTolerance
        };

        var result = Validator.Validate(null, options);

        Assert.False(result.Succeeded);
        Assert.Contains("Workers:AccountIntegrityMonitor", result.FailureMessage);
    }

    /// <summary>
    /// The confirmation delay must stay below the derived pass time limit, otherwise the
    /// confirming second measurement could never fit into one pass.
    /// </summary>
    [Fact]
    public void Validate_ShouldFail_WhenConfirmationDelayExceedsPassTimeLimit()
    {
        var options = new AccountIntegrityMonitorOptions
        {
            InitialDelaySeconds = 0,
            IntervalSeconds = 3600,
            ConfirmationDelaySeconds = 599,
            StallToleranceSeconds = 900 // pass time limit = 600 s
        };
        Assert.True(Validator.Validate(null, options).Succeeded);

        options.ConfirmationDelaySeconds = 600;
        var result = Validator.Validate(null, options);
        Assert.False(result.Succeeded);
        Assert.Contains("ConfirmationDelaySeconds", result.FailureMessage);
    }

    /// <summary>
    /// The watchdog interval is capped at 300 seconds even for very large tolerances.
    /// </summary>
    [Fact]
    public void DerivedValues_ShouldCapWatchdogInterval_WhenToleranceIsLarge()
    {
        var options = new AccountIntegrityMonitorOptions
        {
            InitialDelaySeconds = 0,
            IntervalSeconds = 3600,
            ConfirmationDelaySeconds = 60,
            StallToleranceSeconds = 1800
        };
        Assert.Equal(TimeSpan.FromSeconds(300), options.WatchdogInterval);
        Assert.Equal(TimeSpan.FromSeconds(1200), options.PassTimeLimit);
    }

    /// <summary>
    /// The productive <c>appsettings.json</c> carries the documented standard values of all
    /// five entries, so the application starts with first pass after two minutes, hourly
    /// passes, 60-second confirmation and 15-minute tolerance.
    /// </summary>
    [Fact]
    public void AppSettings_ShouldContainDocumentedDefaults_WhenProductive()
    {
        var path = FindAppSettings();
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        var options = new AccountIntegrityMonitorOptions();
        configuration.GetSection(AccountIntegrityMonitorOptions.SectionName).Bind(options);

        Assert.True(options.Enabled);
        Assert.Equal(120, options.InitialDelaySeconds);
        Assert.Equal(3600, options.IntervalSeconds);
        Assert.Equal(60, options.ConfirmationDelaySeconds);
        Assert.Equal(900, options.StallToleranceSeconds);
        Assert.True(Validator.Validate(null, options).Succeeded);
    }

    private static string FindAppSettings()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "FinanceManager.Web", "appsettings.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException("FinanceManager.Web/appsettings.json not found above the test assembly.");
    }
}
