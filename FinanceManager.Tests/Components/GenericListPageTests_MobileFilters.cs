using Bunit;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Components;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Tests for <see cref="GenericListPage{T}"/> covering its filter bar (search input and date-range
/// filter, rendered only when the provider opts in) and its mobile-specific row rendering, which
/// lets a provider supply specialized compact card layouts instead of falling back to the generic
/// mobile card presentation.
/// </summary>
public sealed class GenericListPageTests_MobileFilters : BunitContext
{
    /// <summary>
    /// Verifies that with a provider allowing both search and range filtering, the list renders a
    /// search input and a date-range filter with exactly two date inputs and their two labels -
    /// the filter bar's markup actually reflects what the provider says it supports.
    /// </summary>
    [Fact]
    public void Filters_RenderResponsiveSearchAndRangeClasses()
    {
        var provider = new TestListProvider();

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(GenericListPage<object>));
            builder.AddAttribute(1, "Provider", provider);
            builder.AddAttribute(2, "ShowSearch", true);
            builder.AddAttribute(3, "ShowRange", true);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        Assert.NotNull(cut.Find(".list-filters"));
        Assert.NotNull(cut.Find("input.list-filter-search"));
        Assert.NotNull(cut.Find(".list-filter-range"));
        Assert.Equal(2, cut.FindAll(".list-filter-range input[type='date']").Count);
        Assert.Equal(2, cut.FindAll(".list-filter-range .list-filter-range-label").Count);
    }

    /// <summary>
    /// Verifies that each column header renders a title attribute with the column's title, so the
    /// full header text stays reachable via the native tooltip when the fixed-layout table
    /// truncates it with an ellipsis. A column with an empty title must not emit the attribute.
    /// </summary>
    [Fact]
    public void Th_RendersTitle_WithColumnTitle()
    {
        var cut = RenderAllCellKindsTable();
        var headers = cut.FindAll("thead th");

        Assert.Equal(5, headers.Count);
        Assert.Equal("Text Column", headers[0].GetAttribute("title"));
        Assert.Equal("Symbol Column", headers[1].GetAttribute("title"));
        Assert.Equal("Amount Column", headers[2].GetAttribute("title"));
        Assert.Equal("Html Column", headers[3].GetAttribute("title"));
        Assert.False(headers[4].HasAttribute("title"), "an empty column title must not emit a title attribute");
    }

    /// <summary>
    /// Verifies that a plain text cell renders its full text into the td title attribute, so the
    /// complete value stays reachable via the native tooltip when the fixed-layout table truncates
    /// it with an ellipsis.
    /// </summary>
    [Fact]
    public void Td_RendersTitle_ForTextCell()
    {
        var cut = RenderAllCellKindsTable();
        var cells = GetFirstRecordCells(cut);

        Assert.Equal("A very long text value", cells[0].GetAttribute("title"));
    }

    /// <summary>
    /// Verifies that a currency cell renders the same formatted amount into the td title attribute
    /// that is displayed inside the cell, so the full amount stays readable via tooltip.
    /// </summary>
    [Fact]
    public void Td_RendersTitle_ForCurrencyCell()
    {
        var cut = RenderAllCellKindsTable();
        var cells = GetFirstRecordCells(cut);

        var expected = 123.45m.ToString("C", System.Globalization.CultureInfo.CurrentCulture);
        Assert.Equal(expected, cells[2].GetAttribute("title"));
    }

    /// <summary>
    /// Verifies that a symbol cell renders its caption into the td title attribute and wraps the
    /// image and caption in the <c>cell-symbol</c> flex container the ellipsis CSS rules target.
    /// </summary>
    [Fact]
    public void Td_RendersTitle_ForSymbolCell()
    {
        var cut = RenderAllCellKindsTable();
        var cells = GetFirstRecordCells(cut);

        Assert.Equal("Symbol caption", cells[1].GetAttribute("title"));
        Assert.NotNull(cells[1].QuerySelector("div.cell-symbol"));
    }

    /// <summary>
    /// Verifies that cells carrying raw HTML (<see cref="ListCell.AllowHtml"/>) and cells without
    /// text render no title attribute - markup is meaningless as a tooltip and an empty cell has
    /// nothing to reveal.
    /// </summary>
    [Fact]
    public void Td_OmitsTitle_WhenAllowHtmlOrEmpty()
    {
        var cut = RenderAllCellKindsTable();
        var cells = GetFirstRecordCells(cut);

        Assert.False(cells[3].HasAttribute("title"), "an AllowHtml cell must not render its markup as tooltip");
        Assert.False(cells[4].HasAttribute("title"), "an empty text cell must not render a title attribute");
    }

    /// <summary>
    /// Verifies that the full-width hint row rendered for <see cref="ListRecord.Hint"/> carries the
    /// resolved hint text in its title attribute, because the table-wide ellipsis rule also
    /// truncates hint rows to a single line.
    /// </summary>
    [Fact]
    public void Td_RendersTitle_ForHintRow()
    {
        var cut = RenderAllCellKindsTable();
        var hintCell = cut.Find("tbody td[colspan]");

        Assert.Equal("A very long hint text", hintCell.GetAttribute("title"));
    }

    /// <summary>
    /// Verifies that when a record's <c>MobileRows</c> supplies a specialized two-column layout
    /// (as used for statement-draft date/amount rows), the mobile card renders that layout - with
    /// its muted styling and column labels - instead of the generic column-by-column mobile card,
    /// confirming providers can override the default mobile presentation per record.
    /// </summary>
    [Fact]
    public void MobileCards_RenderSpecializedRows_WhenProvided()
    {
        var provider = new MobileRowsProvider();

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(GenericListPage<object>));
            builder.AddAttribute(1, "Provider", provider);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        var card = cut.Find(".generic-list-mobile-card");
        Assert.Contains("muted-row", card.ClassList);
        Assert.Single(cut.FindAll(".generic-list-mobile-row.two-column.statement-draft-entry-date-amount"));
        Assert.Contains("Date", cut.Markup);
        Assert.Contains("Amount", cut.Markup);
    }

    private IRenderedComponent<Bunit.Rendering.ContainerFragment> RenderAllCellKindsTable()
    {
        var provider = new AllCellKindsProvider();

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(GenericListPage<object>));
            builder.AddAttribute(1, "Provider", provider);
            builder.CloseComponent();
        };

        return Render(fragment);
    }

    private static AngleSharp.Dom.IHtmlCollection<AngleSharp.Dom.IElement> GetFirstRecordCells(IRenderedComponent<Bunit.Rendering.ContainerFragment> cut)
        => cut.FindAll("tbody tr")[0].QuerySelectorAll("td");

    private sealed class TestListProvider : IListProvider
    {
        public IReadOnlyList<object> Items { get; } = new List<object> { new() };
        public bool CanLoadMore => false;
        public bool Loading => false;
        public string Search { get; private set; } = string.Empty;
        public DateTime? RangeFrom { get; private set; }
        public DateTime? RangeTo { get; private set; }
        public IReadOnlyList<ListColumn> Columns { get; } = new[] { new ListColumn("name", "Name") };
        public IReadOnlyList<ListRecord> Records { get; } = new[] { new ListRecord(new[] { new ListCell(ListCellKind.Text, "Item") }, new object()) };
        public bool AllowRangeFiltering => true;
        public bool AllowSearchFiltering => true;
#pragma warning disable CS0067 // test double never raises this event; declared only to satisfy IListProvider
        public event EventHandler? StateChanged;
#pragma warning restore CS0067

        public Task InitializeAsync() => Task.CompletedTask;
        public Task LoadAsync() => Task.CompletedTask;
        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() => Search = string.Empty;
        public void ClearRange() { RangeFrom = null; RangeTo = null; }
        public void SetSearch(string value) => Search = value;
        public void SetRange(DateTime? from, DateTime? to) { RangeFrom = from; RangeTo = to; }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }

    private sealed class AllCellKindsProvider : IListProvider
    {
        public IReadOnlyList<object> Items { get; } = new List<object> { new() };
        public bool CanLoadMore => false;
        public bool Loading => false;
        public string Search { get; private set; } = string.Empty;
        public DateTime? RangeFrom { get; private set; }
        public DateTime? RangeTo { get; private set; }
        public IReadOnlyList<ListColumn> Columns { get; } = new[]
        {
            new ListColumn("text", "Text Column"),
            new ListColumn("symbol", "Symbol Column"),
            new ListColumn("amount", "Amount Column"),
            new ListColumn("html", "Html Column"),
            new ListColumn("empty", string.Empty)
        };
        public IReadOnlyList<ListRecord> Records { get; } = new[]
        {
            new ListRecord(
                new[]
                {
                    new ListCell(ListCellKind.Text, "A very long text value"),
                    new ListCell(ListCellKind.Symbol, "Symbol caption"),
                    new ListCell(ListCellKind.Currency, Amount: 123.45m),
                    new ListCell(ListCellKind.Text, "<b>html</b>", AllowHtml: true),
                    new ListCell(ListCellKind.Text, string.Empty)
                },
                new object(),
                Hint: "A very long hint text")
        };
        public bool AllowRangeFiltering => true;
        public bool AllowSearchFiltering => true;
#pragma warning disable CS0067 // test double never raises this event; declared only to satisfy IListProvider
        public event EventHandler? StateChanged;
#pragma warning restore CS0067

        public Task InitializeAsync() => Task.CompletedTask;
        public Task LoadAsync() => Task.CompletedTask;
        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() => Search = string.Empty;
        public void ClearRange() { RangeFrom = null; RangeTo = null; }
        public void SetSearch(string value) => Search = value;
        public void SetRange(DateTime? from, DateTime? to) { RangeFrom = from; RangeTo = to; }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }

    private sealed class MobileRowsProvider : IListProvider
    {
        public IReadOnlyList<object> Items { get; } = new List<object> { new() };
        public bool CanLoadMore => false;
        public bool Loading => false;
        public string Search { get; private set; } = string.Empty;
        public DateTime? RangeFrom { get; private set; }
        public DateTime? RangeTo { get; private set; }
        public IReadOnlyList<ListColumn> Columns { get; } = new[] { new ListColumn("date", "Date"), new ListColumn("amount", "Amount") };
        public IReadOnlyList<ListRecord> Records { get; } = new[]
        {
            new ListRecord(
                new[]
                {
                    new ListCell(ListCellKind.Text, "7/1/2026", Muted: true),
                    new ListCell(ListCellKind.Currency, Amount: 12.34m, Muted: true)
                },
                new object(),
                MobileRows: new[]
                {
                    new ListMobileRow(
                        new[]
                        {
                            new ListMobileCell("Date", new ListCell(ListCellKind.Text, "7/1/2026", Muted: true)),
                            new ListMobileCell("Amount", new ListCell(ListCellKind.Currency, Amount: 12.34m, Muted: true))
                        },
                        ListMobileRowKind.TwoColumn,
                        "statement-draft-entry-date-amount")
                })
        };
        public bool AllowRangeFiltering => true;
        public bool AllowSearchFiltering => true;
#pragma warning disable CS0067 // test double never raises this event; declared only to satisfy IListProvider
        public event EventHandler? StateChanged;
#pragma warning restore CS0067

        public Task InitializeAsync() => Task.CompletedTask;
        public Task LoadAsync() => Task.CompletedTask;
        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() => Search = string.Empty;
        public void ClearRange() { RangeFrom = null; RangeTo = null; }
        public void SetSearch(string value) => Search = value;
        public void SetRange(DateTime? from, DateTime? to) { RangeFrom = from; RangeTo = to; }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }
}
