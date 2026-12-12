using Bunit;
using FinanceManager.Domain.Attachments;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.ViewModels;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the row-based master-data layout of <see cref="GenericCardPage{TKeyValue}"/>:
/// when <see cref="CardRecord.Rows"/> is set, fields render as 1–2 cells per table row with the
/// sprite icon inside the field box (<c>.card-field-wrap</c>, Issue #620), an optional info text
/// inside the cell, and field hints in a full-width row underneath; a <c>null</c>
/// <see cref="CardRecord.Rows"/> keeps the legacy flat label/value layout.
/// </summary>
public sealed class GenericCardPageRowsTests : BunitContext
{
    /// <summary>
    /// Registers the API client the page injects (never invoked by these tests: all fields are
    /// plain text or currency without lookup editors).
    /// </summary>
    public GenericCardPageRowsTests()
    {
        Services.AddSingleton(Mock.Of<IApiClient>());
    }

    /// <summary>
    /// Verifies the core of the new card UX: a two-field row plus a single-field row render three
    /// <c>td.card-row-cell</c> cells with 50%/50%/100% widths, sprite icons resolve to
    /// <c>icons/sprite.svg#id</c> references next to the labels, the info text lands in a
    /// <c>.card-cell-info</c> element inside its cell, and only the editable field produces a
    /// <c>input.card-input</c> editor.
    /// </summary>
    [Fact]
    public void GenericCardPage_RendersRows_WithIconsAndInfoText()
    {
        var provider = new TestCardViewModel(Services);
        var name = new CardField("L_Name", CardFieldKind.Text, text: "checking", editable: true, icon: "tag");
        var iban = new CardField("L_Iban", CardFieldKind.Text, text: "DE00 1234", icon: "key", infoText: "L_IbanInfo");
        var type = new CardField("L_Type", CardFieldKind.Text, text: "Giro");
        provider.SetRecord(new CardRecord(
            new[] { name, iban, type },
            null,
            new[] { new CardRow(new[] { name, iban }), new CardRow(new[] { type }) }));

        var cut = Render<GenericCardPage<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var cells = cut.FindAll("td.card-row-cell");
        Assert.Equal(3, cells.Count);
        // Issue #672: discrete cell widths are modifier classes, not inline styles.
        Assert.Contains("card-row-cell-half", cells[0].ClassList);
        Assert.Contains("card-row-cell-half", cells[1].ClassList);
        Assert.Contains("card-row-cell-full", cells[2].ClassList);
        Assert.DoesNotContain("style=", cut.Markup);

        // Icons sit inside the field box next to the input, not beside the label (Issue #620).
        var wraps = cut.FindAll(".card-field-wrap");
        Assert.Equal(3, wraps.Count);
        var icons = cut.FindAll(".card-field-wrap svg.card-field-icon use");
        Assert.Equal(2, icons.Count);
        Assert.Equal("icons/sprite.svg#tag", icons[0].GetAttribute("href"));
        Assert.Equal("icons/sprite.svg#key", icons[1].GetAttribute("href"));
        Assert.Empty(cut.FindAll(".card-cell-label svg.card-field-icon"));

        var info = cut.FindAll(".card-cell-info");
        Assert.Single(info);
        Assert.Equal("L_IbanInfo", info[0].TextContent.Trim());

        Assert.Single(cut.FindAll("input.card-input"));
        Assert.Contains("DE00 1234", cut.Markup);
    }

    /// <summary>
    /// Verifies that a field <see cref="CardField.Hint"/> in row mode renders as a separate table
    /// row spanning the number of cells of its row (2 for a two-field row), keeping the hint below
    /// the fields rather than inside a cell.
    /// </summary>
    [Fact]
    public void GenericCardPage_RendersHint_BelowRow_SpanningItsCells()
    {
        var provider = new TestCardViewModel(Services);
        var a = new CardField("L_A", CardFieldKind.Text, text: "x", hint: "L_HintText");
        var b = new CardField("L_B", CardFieldKind.Text, text: "y");
        provider.SetRecord(new CardRecord(new[] { a, b }, null, new[] { new CardRow(new[] { a, b }) }));

        var cut = Render<GenericCardPage<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var hint = cut.FindAll("td").FirstOrDefault(td => td.GetAttribute("colspan") == "2");
        Assert.NotNull(hint);
        Assert.Equal("L_HintText", hint!.TextContent.Trim());
    }

    /// <summary>
    /// Verifies backwards compatibility: a <see cref="CardRecord"/> without <see cref="CardRecord.Rows"/>
    /// still renders the legacy flat layout — one <c>th</c> label cell plus one value cell per field
    /// and no <c>card-row-cell</c> cells at all.
    /// </summary>
    [Fact]
    public void GenericCardPage_FallsBackToFlatLayout_WhenRowsAreNull()
    {
        var provider = new TestCardViewModel(Services);
        var name = new CardField("L_Name", CardFieldKind.Text, text: "checking");
        var iban = new CardField("L_Iban", CardFieldKind.Text, text: "DE00");
        provider.SetRecord(new CardRecord(new[] { name, iban }));

        var cut = Render<GenericCardPage<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        Assert.Empty(cut.FindAll("td.card-row-cell"));
        Assert.Equal(2, cut.FindAll("th").Count);
        Assert.Contains("DE00", cut.Markup);
    }

    /// <summary>
    /// Minimal <see cref="BaseCardViewModel{TKeyValue}"/> stand-in exposing the
    /// <c>protected set</c> model properties (<see cref="BaseCardViewModel{TKeyValue}.CardRecord"/>,
    /// <see cref="BaseCardViewModel{TKeyValue}.InfoBoxes"/>) so the tests can drive the renderer
    /// without a backing entity or API.
    /// </summary>
    private sealed class TestCardViewModel : BaseCardViewModel<(string Key, string Value)>
    {
        public TestCardViewModel(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public override Task LoadAsync(Guid id) => Task.CompletedTask;

        protected override bool IsSymbolUploadAllowed() => false;

        protected override SymbolParentRef GetSymbolParent()
            => new(AttachmentEntityKind.Account, Guid.Empty);

        protected override Task AssignNewSymbolAsync(Guid? attachmentId) => Task.CompletedTask;

        /// <summary>Sets the card model the page renders.</summary>
        /// <param name="record">The card record (flat fields plus optional row structure).</param>
        public void SetRecord(CardRecord record) => CardRecord = record;

        /// <summary>Sets the info boxes rendered next to the card.</summary>
        /// <param name="boxes">The info boxes to expose.</param>
        public void SetBoxes(IReadOnlyList<CardInfoBox> boxes) => InfoBoxes = boxes;
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged (or, for
    /// indexed lookups, the key formatted with the given arguments), so rendered text equals the
    /// resource keys and no resx files are needed.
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
