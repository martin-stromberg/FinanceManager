namespace FinanceManager.Tests.E2E;

/// <summary>
/// Behavior-near unit tests for the central browser launch options factory
/// <see cref="BrowserLaunchHelper.CreateOptions"/> (issue #705). The tests inspect the produced
/// options only — no real browser is started, so they are cheap and deterministic. They pin the
/// engine-selective correctness of the central launch path: chromium launches must carry
/// <c>--disable-custom-jumplist</c> and <c>--test-type</c>, firefox/webkit launches must carry
/// neither, and the channel/fallback
/// configuration must not lose the args.
/// </summary>
public sealed class BrowserLaunchHelperTests
{
    /// <summary>
    /// Chromium options must carry both central jumplist-suppression switches as exactly the
    /// first two <c>Args</c> elements in pinned order: <c>--disable-custom-jumplist</c> first
    /// (issue contract / legacy chromium paths), <c>--test-type</c> second (the switch the
    /// Windows jumplist updater is gated on in Chromium HEAD — source-proven in
    /// <c>chrome/browser/jumplist_updater_win.cc</c>; for the proprietary msedge the suppression
    /// is an empirical local observation to be re-evidenced with version/date in test-results.md).
    /// </summary>
    [Fact]
    public void CreateOptions_Chromium_ContainsDisableCustomJumplistAndTestType()
    {
        var options = BrowserLaunchHelper.CreateOptions(PlaywrightBrowserEngine.Chromium, headless: true, channel: "msedge");

        Assert.NotNull(options.Args);
        Assert.True(options.Args.Count() >= 2, "Chromium args must carry at least the two central switches.");
        Assert.Equal(BrowserLaunchHelper.DisableCustomJumplistArgument, options.Args.ElementAt(0));
        Assert.Equal(BrowserLaunchHelper.TestTypeArgument, options.Args.ElementAt(1));
    }

    /// <summary>
    /// Chromium options must apply headless mode and the configured channel (the msedge default
    /// path of the E2E fixtures).
    /// </summary>
    [Fact]
    public void CreateOptions_Chromium_AppliesHeadlessAndChannel()
    {
        var options = BrowserLaunchHelper.CreateOptions(PlaywrightBrowserEngine.Chromium, headless: true, channel: "msedge");

        Assert.True(options.Headless);
        Assert.Equal("msedge", options.Channel);
    }

    /// <summary>
    /// Chromium options without a channel (the fallback attempt and the channel-less fixtures)
    /// must leave the channel unset while keeping the jumplist-suppression args — this is exactly
    /// the configuration reused by the channel-fallback retry, so the args must survive it.
    /// </summary>
    [Fact]
    public void CreateOptions_ChromiumWithoutChannel_KeepsArgsAndNoChannel()
    {
        var options = BrowserLaunchHelper.CreateOptions(PlaywrightBrowserEngine.Chromium, headless: true, channel: null);

        Assert.Null(options.Channel);
        Assert.NotNull(options.Args);
        Assert.True(options.Args.Count() >= 2, "Chromium args must carry at least the two central switches.");
        Assert.Equal(BrowserLaunchHelper.DisableCustomJumplistArgument, options.Args.ElementAt(0));
        Assert.Equal(BrowserLaunchHelper.TestTypeArgument, options.Args.ElementAt(1));
    }

    /// <summary>
    /// The fallback retry of the central launch path clears the channel on the same options
    /// object; clearing the channel must not affect the args — pinned here because losing the
    /// switch on the fallback attempt would silently reintroduce the jumplist artifacts exactly
    /// on machines without Edge installed.
    /// </summary>
    [Fact]
    public void CreateOptions_FallbackMutation_ChannelResetKeepsArgs()
    {
        var options = BrowserLaunchHelper.CreateOptions(PlaywrightBrowserEngine.Chromium, headless: true, channel: "msedge");

        options.Channel = null;

        Assert.NotNull(options.Args);
        Assert.True(options.Args.Count() >= 2, "Chromium args must carry at least the two central switches.");
        Assert.Equal(BrowserLaunchHelper.DisableCustomJumplistArgument, options.Args.ElementAt(0));
        Assert.Equal(BrowserLaunchHelper.TestTypeArgument, options.Args.ElementAt(1));
    }

    /// <summary>
    /// Firefox and WebKit options must not carry the chromium-internal switch — passing it to a
    /// non-chromium engine could break those launches, and they never produce chromium jumplist
    /// artifacts in the first place.
    /// </summary>
    /// <param name="engine">The non-chromium engine under test.</param>
    [Theory]
    [InlineData(PlaywrightBrowserEngine.Firefox)]
    [InlineData(PlaywrightBrowserEngine.WebKit)]
    public void CreateOptions_NonChromium_DoesNotContainDisableCustomJumplist(PlaywrightBrowserEngine engine)
    {
        var options = BrowserLaunchHelper.CreateOptions(engine, headless: true, channel: "msedge");

        if (options.Args is not null)
        {
            Assert.DoesNotContain(BrowserLaunchHelper.DisableCustomJumplistArgument, options.Args);
            Assert.DoesNotContain(BrowserLaunchHelper.TestTypeArgument, options.Args);
        }
    }

    /// <summary>
    /// Non-chromium engines must never receive a channel even when one is configured, because the
    /// channel concept of the fixtures is chromium-specific (msedge/chrome).
    /// </summary>
    /// <param name="engine">The non-chromium engine under test.</param>
    [Theory]
    [InlineData(PlaywrightBrowserEngine.Firefox)]
    [InlineData(PlaywrightBrowserEngine.WebKit)]
    public void CreateOptions_NonChromium_DoesNotSetChannel(PlaywrightBrowserEngine engine)
    {
        var options = BrowserLaunchHelper.CreateOptions(engine, headless: true, channel: "msedge");

        Assert.Null(options.Channel);
    }
}
