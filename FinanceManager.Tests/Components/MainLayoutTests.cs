using Bunit;
using FinanceManager.Application;
using FinanceManager.Shared.Dtos.Update;
using FinanceManager.Web;
using FinanceManager.Web.Components.Layout;
using FinanceManager.Web.Services;
using FinanceManager.Web.Services.Updates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using msTools.Web.Blazor;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Tests for the <see cref="MainLayout"/> app shell chrome (issue #628): authenticated users get the
/// icon rail with all menu links (including the help entry, which must be marked active while a help
/// page is shown), anonymous visitors get the guest chrome without nav links, and the
/// <c>guest-help</c> modifier is applied to the shell while the current location is inside the help
/// section - the CSS hook that widens the guest content area beyond the 440px login-card width.
/// </summary>
public sealed class MainLayoutTests : BunitContext
{
    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private sealed class FakeInstalledReleaseMetadataProvider : IInstalledReleaseMetadataProvider
    {
        public Task<InstalledReleaseMetadataDto> GetAsync(CancellationToken ct = default)
            => Task.FromResult(new InstalledReleaseMetadataDto("1.2.3", null, null, null, null));
    }

    /// <summary>
    /// Loose JS interop: the layout fires keepalive/loading-bar interop calls from background tasks
    /// (<c>PingKeepaliveAsync</c>, <c>StopLoadingBarAsync</c>) that a strict mock would reject.
    /// </summary>
    public MainLayoutTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void RegisterServices(bool isAuthenticated)
    {
        Services.AddSingleton<ICurrentUserService>(new FakeCurrentUserService { IsAuthenticated = isAuthenticated });
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<Pages>), new PagesStringLocalizer());
        Services.AddScoped<LoadingBarService>();
        Services.AddSingleton<IInstalledReleaseMetadataProvider>(new FakeInstalledReleaseMetadataProvider());
    }

    /// <summary>
    /// An authenticated user sees the icon rail with the full menu link list, including the help entry.
    /// </summary>
    [Fact]
    public void RendersNavRail_WhenAuthenticated()
    {
        RegisterServices(isAuthenticated: true);

        var cut = Render<MainLayout>();

        var navLinks = cut.Find("nav.sidebar .nav-links");
        Assert.NotNull(navLinks.QuerySelector("a[href='help']"));
        Assert.NotNull(navLinks.QuerySelector("a[href='list/accounts']"));
        Assert.DoesNotContain("guest", cut.Find(".app-shell").ClassList);
    }

    /// <summary>
    /// The rail help entry disables Blazor enhanced navigation (<c>data-enhance-nav="false"</c>) so
    /// reaching <c>/help</c> always triggers a full page load (issue #627): the static help surface
    /// ships <c>help-search.js</c> instead of <c>blazor.web.js</c>, and a script element patched into
    /// the DOM by an enhanced navigation would never execute - leaving the help search dead.
    /// </summary>
    [Fact]
    public void HelpNavEntry_DisablesEnhancedNavigation_WhenAuthenticated()
    {
        RegisterServices(isAuthenticated: true);

        var cut = Render<MainLayout>();

        var helpLink = cut.Find("nav.sidebar .nav-links a[href='help']");
        Assert.Equal("false", helpLink.GetAttribute("data-enhance-nav"));
    }

    /// <summary>
    /// An authenticated user on a help route sees the rail help entry marked active and the section
    /// title resolved to the help resource.
    /// </summary>
    [Fact]
    public void HelpNavEntry_IsActive_OnHelpRoute_WhenAuthenticated()
    {
        RegisterServices(isAuthenticated: true);

        var cut = Render<MainLayout>();
        Services.GetRequiredService<NavigationManager>().NavigateTo("help");

        cut.WaitForAssertion(() =>
        {
            var helpLink = cut.Find("nav.sidebar .nav-links a[href='help']");
            Assert.Contains("active", helpLink.ClassList);
        });
    }

    /// <summary>
    /// An anonymous visitor gets the guest chrome: the <c>guest</c> class on the shell and no nav
    /// link list at all (the rail only carries brand plus login status).
    /// </summary>
    [Fact]
    public void RendersGuestChrome_WhenNotAuthenticated()
    {
        RegisterServices(isAuthenticated: false);

        var cut = Render<MainLayout>();

        Assert.Contains("guest", cut.Find(".app-shell").ClassList);
        Assert.Null(cut.Find("nav.sidebar").QuerySelector(".nav-links"));
    }

    /// <summary>
    /// While the current location is inside the help section, an anonymous shell additionally carries
    /// <c>guest-help</c> - the CSS hook that widens the guest content column; navigating back to a
    /// regular section removes the modifier again.
    /// </summary>
    [Fact]
    public void GuestHelpClass_TracksHelpSection_WhenNotAuthenticated()
    {
        RegisterServices(isAuthenticated: false);

        var cut = Render<MainLayout>();
        var nav = Services.GetRequiredService<NavigationManager>();

        nav.NavigateTo("help");
        cut.WaitForAssertion(() =>
            Assert.Contains("guest-help", cut.Find(".app-shell").ClassList));

        nav.NavigateTo("list/accounts");
        cut.WaitForAssertion(() =>
            Assert.DoesNotContain("guest-help", cut.Find(".app-shell").ClassList));
    }
}
