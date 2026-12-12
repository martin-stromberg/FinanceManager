using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Verifies in the real server-rendered response HTML that the CSP-compatible reconnect modal
/// (Issue #672, Paket 10) is present in the normal interactive shell - so the framework cannot
/// fall back to the inline-style DefaultReconnectDisplay - and absent from the static help surface.
/// </summary>
public sealed class ReconnectModalRenderTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the tests with the shared web application factory.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public ReconnectModalRenderTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>The interactive shell contains the hidden reconnect modal exactly once, before
    /// <c>blazor.web.js</c>, wired through the external script only.</summary>
    [Fact]
    public async Task InteractiveShell_ContainsHiddenReconnectModal()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/login", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var modalMatches = Regex.Matches(html, "id=\"components-reconnect-modal\"");
        Assert.Single(modalMatches);

        var modalIndex = html.IndexOf("id=\"components-reconnect-modal\"", StringComparison.Ordinal);
        var blazorIndex = html.IndexOf("src=\"_framework/blazor.web.js\"", StringComparison.Ordinal);
        Assert.True(blazorIndex > modalIndex, "The modal must exist in the DOM before blazor.web.js starts.");
        Assert.Contains("js/fm-reconnect-modal.js", html, StringComparison.Ordinal);

        // The opening tag of the modal must carry the hidden base state and no inline styles.
        var openTagStart = html.LastIndexOf('<', modalIndex);
        var openTagEnd = html.IndexOf('>', modalIndex);
        var openTag = html[openTagStart..(openTagEnd + 1)];
        Assert.Contains("components-reconnect-hide", openTag, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", openTag, StringComparison.OrdinalIgnoreCase);

        // The complete modal fragment must not contain style attributes, style elements or inline handlers.
        var modalEnd = html.IndexOf("</body>", modalIndex, StringComparison.Ordinal);
        var fragment = html[modalIndex..modalEnd];
        Assert.DoesNotContain("<style", fragment, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(new Regex("\\sstyle\\s*=", RegexOptions.IgnoreCase), fragment);
        Assert.DoesNotMatch(new Regex("\\son(click|load|error|mouseover|focus|submit)\\s*=", RegexOptions.IgnoreCase), fragment);
    }

    /// <summary>The static help surface never renders the interactive reconnect modal or its script.</summary>
    [Fact]
    public async Task HelpSurface_OmitsReconnectModal()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/help", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("components-reconnect-modal", html, StringComparison.Ordinal);
        Assert.DoesNotContain("js/fm-reconnect-modal.js", html, StringComparison.Ordinal);
    }
}
