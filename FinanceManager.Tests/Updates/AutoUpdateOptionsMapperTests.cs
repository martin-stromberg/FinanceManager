using FinanceManager.Shared.Dtos.Update;
using FinanceManager.Web.Services.Updates;
using msTools.Updater;

namespace FinanceManager.Tests.Updates;

/// <summary>
/// Covers <see cref="AutoUpdateOptionsMapper"/>, the translation layer between the user-facing
/// <see cref="UpdateSettingsDto"/> saved via the settings UI and the msTools.Updater runtime's
/// <see cref="AutoUpdateOptions"/>: field mapping in both directions, preserving a non-GitHub update source (used
/// for local/dev testing) instead of overwriting it, and building the twice-daily source-check time windows
/// including the midnight-crossing case.
/// </summary>
public sealed class AutoUpdateOptionsMapperTests
{
    /// <summary>
    /// Verifies that applying a settings DTO copies every runtime-relevant field (service name, executable path,
    /// download path, health timeout, scheduled install time, prerelease opt-in) onto the options object, and
    /// derives the source-check interval/time-ranges from the configured start/end window.
    /// </summary>
    [Fact]
    public void ApplySettings_CopiesRuntimeRelevantFieldsOntoOptions()
    {
        var options = new AutoUpdateOptions();
        var settings = new UpdateSettingsDto(true, "owner", "repo", "update.json", new TimeOnly(20, 0), new TimeOnly(6, 0), new TimeOnly(3, 30), "svc", "/path/exe", "custom-updates", 90, true);

        AutoUpdateOptionsMapper.ApplySettings(options, settings);

        Assert.True(options.Enabled);
        Assert.Equal(AutoUpdateOptionsMapper.DailySourceCheckIntervalMinutes, options.SourceCheck.Interval);
        Assert.Equal(14, (options.SourceCheck.TimeRanges).Count());
        Assert.Equal("svc", options.ServiceName);
        Assert.Equal("/path/exe", options.ExecutablePath);
        Assert.Equal("custom-updates", options.DownloadPath);
        Assert.Equal(90, options.HealthTimeoutSeconds);
        Assert.Equal(new TimeOnly(3, 30), options.ScheduledInstallTime);
        Assert.True(options.AllowPrereleaseUpdates);
        Assert.True(options.EnableAutomaticInstallation);
    }

    /// <summary>
    /// Verifies that <see cref="AutoUpdateOptions.EnableAutomaticInstallation"/> - which has no dedicated field in
    /// the settings UI - is turned off when no scheduled install time is configured, even if it was previously on.
    /// Without this, a cleared schedule would still let a stale "automatic installation allowed" flag linger, and a
    /// configured schedule time with the flag stuck off would mean the scheduled install silently never runs (the
    /// exact defect this mapping prevents).
    /// </summary>
    [Fact]
    public void ApplySettings_WhenScheduledInstallTimeIsNull_DisablesAutomaticInstallation()
    {
        var options = new AutoUpdateOptions { EnableAutomaticInstallation = true };
        var settings = new UpdateSettingsDto(true, "owner", "repo", "update.json", new TimeOnly(20, 0), new TimeOnly(6, 0), null, null, null, "updates", 120, true);

        AutoUpdateOptionsMapper.ApplySettings(options, settings);

        Assert.False(options.EnableAutomaticInstallation);
    }

    /// <summary>
    /// Verifies the inverse mapping: converting the current <see cref="AutoUpdateOptions"/> back into an
    /// <see cref="UpdateSettingsDto"/> for display in the settings UI reflects every field, including the
    /// repository identity that is not stored on the options object itself and must be threaded through by the
    /// caller.
    /// </summary>
    [Fact]
    public void ToSettingsDto_ReflectsCurrentOptionsState()
    {
        var options = new AutoUpdateOptions
        {
            Enabled = true,
            ServiceName = "svc",
            ExecutablePath = "/path/exe",
            DownloadPath = "custom-updates",
            HealthTimeoutSeconds = 90,
            ScheduledInstallTime = new TimeOnly(3, 30),
            AllowPrereleaseUpdates = true,
        };
        options.SourceCheck.Interval = AutoUpdateOptionsMapper.DailySourceCheckIntervalMinutes;
        options.SourceCheck.TimeRanges = AutoUpdateOptionsMapper.BuildSourceCheckTimeRanges(new TimeOnly(20, 0), new TimeOnly(6, 0)).ToList();

        var dto = AutoUpdateOptionsMapper.ToSettingsDto(options, "owner", "repo", "update.json");

        Assert.True(dto.Enabled);
        Assert.Equal("owner", dto.RepositoryOwner);
        Assert.Equal("repo", dto.RepositoryName);
        Assert.Equal("update.json", dto.ManifestAssetName);
        Assert.Equal(new TimeOnly(20, 0), dto.SourceCheckStartTime);
        Assert.Equal(new TimeOnly(6, 0), dto.SourceCheckEndTime);
        Assert.Equal("svc", dto.ServiceName);
        Assert.Equal("/path/exe", dto.ExecutablePath);
        Assert.Equal("custom-updates", dto.WorkingDirectory);
        Assert.Equal(90, dto.HealthTimeoutSeconds);
        Assert.Equal(new TimeOnly(3, 30), dto.ScheduledInstallTime);
        Assert.True(dto.IncludePrereleases);
    }

    /// <summary>
    /// Verifies that applying a settings DTO and immediately mapping the resulting options back to a DTO reproduces
    /// the original values exactly - the round-trip guarantee that keeps the settings UI from silently drifting
    /// from what was saved after a save/reload cycle.
    /// </summary>
    [Fact]
    public void ApplySettings_ThenToSettingsDto_RoundTripsRuntimeRelevantFields()
    {
        var options = new AutoUpdateOptions();
        var original = new UpdateSettingsDto(false, "owner", "repo", "update.json", new TimeOnly(20, 0), new TimeOnly(6, 0), null, null, null, "updates", 30, true);

        AutoUpdateOptionsMapper.ApplySettings(options, original);
        var roundTripped = AutoUpdateOptionsMapper.ToSettingsDto(options, original.RepositoryOwner, original.RepositoryName, original.ManifestAssetName);

        Assert.Equal(original, roundTripped);
    }

    /// <summary>
    /// Verifies that when the current update source is already a GitHub source, saving new repository settings
    /// replaces it with a freshly constructed <see cref="AutoUpdateGithubSource"/> for the new owner/repo/prerelease
    /// combination - a GitHub source is immutable per repository, so changing the repository requires swapping the
    /// instance rather than mutating it in place.
    /// </summary>
    [Fact]
    public void ApplySettings_WhenSourceIsGithubSource_ReplacesSourceWithUpdatedRepository()
    {
        var options = new AutoUpdateOptions { Source = AutoUpdateGithubSource.Create("old-owner", "old-repo") };
        var previousSource = options.Source;
        var settings = new UpdateSettingsDto(true, "new-owner", "new-repo", "manifest.json", new TimeOnly(20, 0), new TimeOnly(6, 0), null, null, null, "updates", 120, true);

        AutoUpdateOptionsMapper.ApplySettings(options, settings);

        Assert.NotSame(previousSource, options.Source);
        Assert.IsType<AutoUpdateGithubSource>(options.Source);
        Assert.True(options.AllowPrereleaseUpdates);
        Assert.True(ReadGithubIncludePrereleases((AutoUpdateGithubSource)options.Source!));
    }

    /// <summary>
    /// Verifies that when the configured update source is not a GitHub source (e.g. a local-folder source used for
    /// development/testing update packages), saving repository settings does not touch it - the settings UI only
    /// edits GitHub-related fields, and must not accidentally clobber a deliberately configured local override
    /// source with a GitHub source built from stale/default repository values.
    /// </summary>
    [Fact]
    public void ApplySettings_WhenSourceIsNotGithubSource_LeavesSourceUnchanged()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var localSource = new AutoUpdateLocalFolderSource(dir.FullName);
            var options = new AutoUpdateOptions { Source = localSource };
            var settings = new UpdateSettingsDto(true, "owner", "repo", "manifest.json", new TimeOnly(20, 0), new TimeOnly(6, 0), null, null, null, "updates", 120, true);

            AutoUpdateOptionsMapper.ApplySettings(options, settings);

            Assert.Same(localSource, options.Source);
            Assert.True(options.AllowPrereleaseUpdates);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Verifies that a source-check window spanning midnight (e.g. 20:00 to 06:00) is split into the two daily
    /// segments needed so the evaluator treats both "before midnight" and "after midnight" times as within the
    /// window, while a time clearly outside the window (midday) is correctly rejected - a naive single-range
    /// comparison would incorrectly exclude one side of a midnight-crossing window.
    /// </summary>
    [Fact]
    public void BuildSourceCheckTimeRanges_WhenWindowCrossesMidnight_AllowsBothPartsOnEachDay()
    {
        var ranges = AutoUpdateOptionsMapper.BuildSourceCheckTimeRanges(new TimeOnly(20, 0), new TimeOnly(6, 0));
        var evaluator = new SourceCheckWindowEvaluator();

        Assert.Equal(14, (ranges).Count());
        Assert.True(evaluator.IsWithinWindow(ranges, new DateTimeOffset(2026, 8, 3, 21, 0, 0, TimeSpan.Zero)));
        Assert.True(evaluator.IsWithinWindow(ranges, new DateTimeOffset(2026, 8, 4, 2, 0, 0, TimeSpan.Zero)));
        Assert.False(evaluator.IsWithinWindow(ranges, new DateTimeOffset(2026, 8, 4, 12, 0, 0, TimeSpan.Zero)));
    }

    private static bool ReadGithubIncludePrereleases(AutoUpdateGithubSource source)
        => (bool)typeof(AutoUpdateGithubSource)
            .GetField("_includePrereleases", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(source)!;
}
