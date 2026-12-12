using Bunit;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Regression tests for the Issue #672 package-2 migration of <see cref="GenericListPage{T}"/>:
/// column widths are emitted as finite token classes (<see cref="FmWidthTokens"/>), alignments and
/// muted states as modifier classes, and the rendered markup must not contain any inline
/// <c>style</c> attribute.
/// </summary>
public sealed class GenericListPageCspMigrationTests : BunitContext
{
    private IRenderedComponent<Bunit.Rendering.ContainerFragment> RenderList(IListProvider provider)
    {
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(GenericListPage<object>));
            builder.AddAttribute(1, "Provider", provider);
            builder.CloseComponent();
        };
        return Render(fragment);
    }

    /// <summary>
    /// Verifies that a column width registered in the width-token inventory renders as the
    /// matching token class on both the header cell and the data cell, that no width is emitted
    /// inline, and that the whole component markup stays free of <c>style</c> attributes.
    /// </summary>
    [Fact]
    public void Columns_RenderWidthTokenClasses_NoInlineStyles()
    {
        var cut = RenderList(new WidthTokenProvider());

        var headers = cut.FindAll("thead th");
        Assert.Contains("fm-w-pct-28", headers[0].ClassList);
        Assert.Contains("fm-align-right", headers[1].ClassList);
        Assert.Contains("fm-w-pct-12", headers[1].ClassList);
        // the fill column without width gets no token class at all
        Assert.DoesNotContain(headers[2].ClassList, c => c.StartsWith("fm-w-", StringComparison.Ordinal));

        var cells = cut.FindAll("tbody tr.list-data-row td");
        Assert.Contains("fm-w-pct-28", cells[0].ClassList);
        Assert.Contains("fm-align-right", cells[1].ClassList);

        Assert.DoesNotContain("style=", cut.Markup);
    }

    /// <summary>
    /// Verifies the discrete muted states: a muted record renders the clickable-row class plus the
    /// muted-row modifier on the tr and the cell-muted modifier on the muted cell instead of the
    /// former inline opacity/cursor declarations.
    /// </summary>
    [Fact]
    public void MutedStates_RenderAsModifierClasses()
    {
        var cut = RenderList(new MutedProvider());

        var row = cut.Find("tbody tr.list-data-row");
        Assert.Contains("muted-row", row.ClassList);
        Assert.Null(row.GetAttribute("style"));

        var cells = cut.FindAll("tbody tr.list-data-row td");
        Assert.Contains("cell-muted", cells[0].ClassList);
        Assert.DoesNotContain("cell-muted", cells[1].ClassList);

        Assert.DoesNotContain("style=", cut.Markup);
    }

    /// <summary>Provider with a percent width, a right-aligned percent width and a widthless fill column.</summary>
    private sealed class WidthTokenProvider : TestProviderBase
    {
        public override IReadOnlyList<ListColumn> Columns { get; } = new[]
        {
            new ListColumn("name", "Name", "28%"),
            new ListColumn("amount", "Amount", "12%", ListColumnAlign.Right),
            new ListColumn("fill", "Fill")
        };

        public override IReadOnlyList<ListRecord> Records { get; } = new[]
        {
            new ListRecord(
                new[]
                {
                    new ListCell(ListCellKind.Text, "text"),
                    new ListCell(ListCellKind.Currency, Amount: 1m),
                    new ListCell(ListCellKind.Text, "fill")
                },
                new object())
        };
    }

    /// <summary>Provider whose single record is muted in its first cell.</summary>
    private sealed class MutedProvider : TestProviderBase
    {
        public override IReadOnlyList<ListColumn> Columns { get; } = new[]
        {
            new ListColumn("a", "A"),
            new ListColumn("b", "B")
        };

        public override IReadOnlyList<ListRecord> Records { get; } = new[]
        {
            new ListRecord(
                new[]
                {
                    new ListCell(ListCellKind.Text, "muted", Muted: true),
                    new ListCell(ListCellKind.Text, "normal")
                },
                new object())
        };
    }

    /// <summary>Minimal <see cref="IListProvider"/> base; concrete fixtures only supply columns and records.</summary>
    private abstract class TestProviderBase : IListProvider
    {
        public IReadOnlyList<object> Items { get; } = new List<object> { new() };
        public bool CanLoadMore => false;
        public bool Loading => false;
        public string Search { get; private set; } = string.Empty;
        public DateTime? RangeFrom { get; private set; }
        public DateTime? RangeTo { get; private set; }
        public abstract IReadOnlyList<ListColumn> Columns { get; }
        public abstract IReadOnlyList<ListRecord> Records { get; }
        public bool AllowRangeFiltering => false;
        public bool AllowSearchFiltering => false;
#pragma warning disable CS0067 // test double never raises this event; declared only to satisfy IListProvider
        public event EventHandler? StateChanged;
#pragma warning restore CS0067

        public Task InitializeAsync() => Task.CompletedTask;
        public Task LoadAsync() => Task.CompletedTask;
        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() { }
        public void ClearRange() { }
        public void SetSearch(string value) { }
        public void SetRange(DateTime? from, DateTime? to) { }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }
}
