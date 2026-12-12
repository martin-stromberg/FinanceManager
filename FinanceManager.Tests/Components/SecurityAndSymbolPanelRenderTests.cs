using Bunit;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Rendering regression tests for the package-7e/7f CSP migration of the security-price import
/// and symbol-preview panels. Besides pinning the zero-inline-style markup, they verify that
/// component-rendered elements carry the classes consumed by <c>app.MiscClusters.css</c>.
/// </summary>
public sealed class SecurityAndSymbolPanelRenderTests : BunitContext
{
    /// <summary>
    /// Registers the API and localization services required by the security import panel.
    /// </summary>
    public SecurityAndSymbolPanelRenderTests()
    {
        Services.AddSingleton(Mock.Of<IApiClient>());
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<Pages>), new PagesStringLocalizer());
    }

    /// <summary>
    /// The rendered file input itself must receive the hiding class; moving the former inline
    /// style to the component markup would otherwise silently re-show the native file input.
    /// </summary>
    [Fact]
    public void SecurityPriceImportPanel_RendersHiddenInputClass_AndNoInlineStyles()
    {
        var cut = Render<SecurityPriceImportPanel>(parameters => parameters
            .Add(panel => panel.SecurityId, Guid.NewGuid()));

        var input = cut.Find("input[type=file]");
        Assert.Contains("security-price-import-input", input.ClassList);
        Assert.Contains("security-price-import", cut.Find("div").ClassList);
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The symbol preview must retain its extracted geometry class contract without inline styles.
    /// </summary>
    [Fact]
    public void SymbolPreviewPanel_RendersGeometryClasses_AndNoInlineStyles()
    {
        var id = Guid.NewGuid();
        var cut = Render<SymbolPreviewPanel>(parameters => parameters
            .Add(panel => panel.SymbolAttachmentId, id));

        var image = cut.Find("img");
        Assert.Equal($"api/attachments/{id}/download", image.GetAttribute("src"));
        Assert.Contains("symbol-preview-image", image.ClassList);
        Assert.Contains("symbol-preview", cut.Find("div").ClassList);
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }
}
