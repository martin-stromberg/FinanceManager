namespace FinanceManager.Tests.Integration;

/// <summary>
/// Controls how the <see cref="TestWebApplicationFactory"/> handles the application's
/// <c>BackgroundTaskRunner</c> hosted service.
/// </summary>
public enum BackgroundTaskRunnerMode
{
    /// <summary>
    /// The runner is not registered, matching the historical behavior of the test factory.
    /// This is the default.
    /// </summary>
    Disabled = 0,

    /// <summary>
    /// The real runner is registered as a hosted service and starts together with the host.
    /// </summary>
    Automatic = 1,

    /// <summary>
    /// The real runner is registered but does not start with the host; the test starts it
    /// explicitly through <see cref="TestWebApplicationFactory.StartBackgroundTaskRunnerAsync"/>.
    /// </summary>
    Manual = 2
}
