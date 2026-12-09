using Bunit;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers <see cref="StandardSymbolPickerPanel"/>: the fixed <see cref="StandardSymbolCatalog"/>
/// renders one picker item per entry (each loading its asset through the shared
/// <c>api/attachments/{id}/download</c> route), a pick forwards the catalog id to
/// <c>OnPickAsync</c>, and the overlay closes afterwards — also when the pick callback throws.
/// </summary>
public sealed class StandardSymbolPickerPanelTests : BunitContext
{
    /// <summary>
    /// Registers the passthrough localizer (echoed keys) required by the panel.
    /// </summary>
    public StandardSymbolPickerPanelTests()
    {
        Services.AddSingleton<IStringLocalizer<Pages>>(new PassthroughLocalizer<Pages>());
    }

    /// <summary>
    /// The grid must contain exactly one item per <see cref="StandardSymbolCatalog"/> entry, each
    /// addressing its fixed catalog id through the attachment download route and carrying the
    /// (here echoed) localized entry title.
    /// </summary>
    [Fact]
    public void Renders_OneItemPerCatalogEntry()
    {
        var cut = Render<StandardSymbolPickerPanel>();

        var items = cut.FindAll(".standard-symbol-item");
        Assert.Equal(StandardSymbolCatalog.Entries.Count, items.Count);

        var first = StandardSymbolCatalog.Entries[0];
        var img = items[0].QuerySelector("img");
        Assert.NotNull(img);
        Assert.Equal($"api/attachments/{first.Id}/download", img!.GetAttribute("src"));
        Assert.Equal(first.TitleResourceKey, items[0].GetAttribute("title"));
        Assert.Contains(first.TitleResourceKey, items[0].TextContent);
        Assert.Contains("standard-symbol-image", img.ClassList);
        Assert.Contains("standard-symbol-title", items[0].QuerySelector("span")!.ClassList);
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Picking an entry must invoke <c>OnPickAsync</c> with that entry's fixed catalog id and then
    /// close the overlay via the cascading <c>OverlayClose</c> action.
    /// </summary>
    [Fact]
    public void Pick_ForwardsCatalogId_AndClosesOverlay()
    {
        Guid? picked = null;
        var closed = 0;
        var cut = Render<StandardSymbolPickerPanel>(parameters => parameters
            .Add(p => p.OnPickAsync, (Func<Guid, Task>)(id => { picked = id; return Task.CompletedTask; }))
            .AddCascadingValue("OverlayClose", (Action)(() => closed++)));

        var entry = StandardSymbolCatalog.Entries[1];
        cut.FindAll(".standard-symbol-item")[1].Click();

        Assert.Equal(entry.Id, picked);
        Assert.Equal(1, closed);
    }

    /// <summary>
    /// A throwing <c>OnPickAsync</c> callback must propagate the failure (so the caller can surface
    /// it) while the overlay still closes — the close happens in a <c>finally</c> block.
    /// </summary>
    [Fact]
    public void Pick_ClosesOverlay_EvenWhenCallbackThrows()
    {
        var closed = 0;
        var cut = Render<StandardSymbolPickerPanel>(parameters => parameters
            .Add(p => p.OnPickAsync, (Func<Guid, Task>)(_ => Task.FromException(new InvalidOperationException("pick failed"))))
            .AddCascadingValue("OverlayClose", (Action)(() => closed++)));

        Assert.Throws<InvalidOperationException>(() => cut.FindAll(".standard-symbol-item")[0].Click());
        Assert.Equal(1, closed);
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged so rendered
    /// text equals the resource keys and no resx files are needed.
    /// </summary>
    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments]
            => new(name, string.Format(name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }
}
