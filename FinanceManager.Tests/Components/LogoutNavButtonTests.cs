using Bunit;
using FinanceManager.Web;
using FinanceManager.Web.Components;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Tests for the <see cref="LogoutNavButton"/> component (issue #628): the logout control is a plain
/// HTML form posting to the relative <c>api/auth/logout</c> endpoint instead of a Blazor
/// <c>@onclick</c> handler, so it keeps working on statically rendered pages without a circuit - most
/// notably the help pages, which deliberately ship no <c>blazor.web.js</c>.
/// </summary>
public sealed class LogoutNavButtonTests : BunitContext
{
    private void RegisterLocalization()
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<Pages>), new PagesStringLocalizer());
    }

    /// <summary>
    /// The rendered markup must contain a POST form targeting the relative logout endpoint with a
    /// submit button carrying the nav-action styling - and no <c>onclick</c> handler, which would be
    /// dead markup on circuit-less pages.
    /// </summary>
    [Fact]
    public void RendersPostForm_ToRelativeLogoutEndpoint()
    {
        RegisterLocalization();

        var cut = Render<LogoutNavButton>();

        var form = cut.Find("form.nav-action-form");
        Assert.Equal("post", form.GetAttribute("method"));
        Assert.Equal("api/auth/logout", form.GetAttribute("action"));

        var button = form.QuerySelector("button.nav-action");
        Assert.NotNull(button);
        Assert.Equal("submit", button!.GetAttribute("type"));
        Assert.Null(button.GetAttribute("onclick"));
        Assert.DoesNotContain("onclick", cut.Markup, System.StringComparison.OrdinalIgnoreCase);
    }
}
