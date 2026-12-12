using System.Globalization;
using Bunit;
using FinanceManager.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Verifies the server-rendered, CSP-compatible Blazor reconnect UI (Issue #672, Paket 10):
/// the modal element exists at framework startup in the hidden base state, carries neither
/// style attributes nor style elements nor inline event handlers, covers every framework
/// state through its inner blocks, and renders localized texts from the de/en resources.
/// </summary>
public sealed class ReconnectModalTests : BunitContext
{
    /// <summary>Registers the real localization pipeline so resx-backed texts are asserted.</summary>
    public ReconnectModalTests()
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
    }

    /// <summary>The modal element exists in the hidden base state so the framework activates
    /// the CSP-compatible UserSpecifiedDisplay path instead of the inline-style DefaultReconnectDisplay.</summary>
    [Fact]
    public void ReconnectModal_RendersHiddenBaseStateWithoutInlineStyles()
    {
        var cut = Render<ReconnectModal>();

        var modal = cut.Find("#components-reconnect-modal");
        Assert.Contains("components-reconnect-hide", modal.ClassList);
        Assert.False(modal.HasAttribute("style"));

        Assert.Empty(cut.FindAll("style"));
        Assert.Empty(cut.FindAll("[style]"));

        foreach (var element in cut.FindAll("#components-reconnect-modal *"))
        {
            foreach (var attribute in element.Attributes)
            {
                Assert.False(attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase),
                    $"Inline event handler attribute '{attribute.Name}' is forbidden under the hardened script-src CSP.");
            }
        }
    }

    /// <summary>Every framework state except the hidden base state is covered by exactly one
    /// inner state block, and all three required actions (retry/resume/reload) exist as real buttons.</summary>
    [Fact]
    public void ReconnectModal_CoversAllFrameworkStatesAndActions()
    {
        var cut = Render<ReconnectModal>();

        var states = cut.FindAll("[data-reconnect-state]")
            .Select(element => element.GetAttribute("data-reconnect-state"))
            .ToList();

        var covered = states.SelectMany(value => value!.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet(StringComparer.Ordinal);
        foreach (var required in new[] { "show", "retrying", "failed", "paused", "resume-failed", "rejected" })
        {
            Assert.Contains(required, covered);
        }

        var actions = cut.FindAll("[data-reconnect-action]")
            .Select(element => element.GetAttribute("data-reconnect-action"))
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("retry", actions);
        Assert.Contains("resume", actions);
        Assert.Contains("reload", actions);

        foreach (var button in cut.FindAll("button"))
        {
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.False(button.HasAttribute("onclick"));
        }
    }

    /// <summary>The per-second countdown is excluded from the alertdialog live region so screen
    /// readers do not announce every tick (usability review B1).</summary>
    [Fact]
    public void ReconnectModal_CountdownIsHiddenFromAssistiveTechnology()
    {
        var cut = Render<ReconnectModal>();

        var countdown = cut.Find(".reconnect-countdown");
        Assert.Equal("true", countdown.GetAttribute("aria-hidden"));
    }

    /// <summary>The non-blocking states show/retrying are pure notifications without manual actions:
    /// the framework retries automatically, and a competing retry button would contradict that
    /// behavior and steal focus (usability review B2/B7). Manual actions start at the failed state.</summary>
    [Fact]
    public void ReconnectModal_NonBlockingStatesOfferNoManualActions()
    {
        var cut = Render<ReconnectModal>();

        foreach (var state in new[] { "show", "retrying" })
        {
            var block = cut.Find($"[data-reconnect-state='{state}']");
            Assert.Empty(block.QuerySelectorAll("[data-reconnect-action]"));
        }

        var failedBlock = cut.Find("[data-reconnect-state='failed']");
        Assert.NotEmpty(failedBlock.QuerySelectorAll("[data-reconnect-action='retry']"));
        Assert.NotEmpty(failedBlock.QuerySelectorAll("[data-reconnect-action='reload']"));
    }

    /// <summary>German UI culture renders the German resource texts.</summary>
    [Fact]
    public void ReconnectModal_RendersGermanTexts()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("de");
            var cut = Render<ReconnectModal>();
            Assert.Contains("Verbindung unterbrochen", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Erneut versuchen", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Seite neu laden", cut.Markup, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>English UI culture renders the English resource texts.</summary>
    [Fact]
    public void ReconnectModal_RendersEnglishTexts()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var cut = Render<ReconnectModal>();
            Assert.Contains("Connection interrupted", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Retry", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Reload page", cut.Markup, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
