using System.Globalization;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Accounts;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Accounts;

/// <summary>
/// Tests the read-only detail list of diverging reconciliation period values, including its empty,
/// missing-entry and unreadable-value representations.
/// </summary>
public sealed class AccountReconciliationAggregateListViewModelTests
{
    /// <summary>
    /// Verifies that all details of the requested entry are loaded in one non-paged read-only list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadAllAggregateDetailsWithoutPaging()
    {
        var entryId = Guid.NewGuid();
        var api = new Mock<IApiClient>();
        var detail = CreateDetail(entryId);
        api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([detail]);

        var vm = CreateViewModel(api, entryId);
        await vm.InitializeAsync();

        Assert.True(vm.Loaded);
        Assert.False(vm.EntryMissing);
        var item = Assert.Single(vm.Items);
        Assert.Equal(detail.Id, item.Id);
        Assert.False(vm.CanLoadMore);
        Assert.False(vm.AllowRangeFiltering);
        Assert.False(vm.AllowSearchFiltering);
        Assert.Equal([BackgroundTaskType.AccountReconciliation], vm.VisibleBackgroundTaskTypes);
        api.Verify(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that a 404 mapped to null by the API client is shown as a missing protocol entry,
    /// not as an empty detail list.
    /// </summary>
    [Fact]
    public async Task Records_ShouldShowMissingEntryMessage_WhenApiReturnsNull()
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<AccountReconciliationAggregateEntryDto>?)null);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            Assert.True(vm.EntryMissing);
            var record = Assert.Single(vm.Records);
            Assert.Equal("Der Protokollsatz wurde nicht gefunden.", record.Cells[0].Text);
        });

    /// <summary>
    /// Verifies the deliberate empty-state text for accounts whose balances were corrected without
    /// any diverging period values.
    /// </summary>
    [Fact]
    public async Task Records_ShouldShowEmptyMessage_WhenNoPeriodValuesWereCorrected()
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            Assert.False(vm.EntryMissing);
            var record = Assert.Single(vm.Records);
            Assert.Equal("Keine Periodenwerte berichtigt", record.Cells[0].Text);
        });

    /// <summary>
    /// Verifies the core financial-data rule for detail rows: an unreadable amount keeps its raw
    /// evidence and dependent values say unreadable instead of becoming zero.
    /// </summary>
    [Fact]
    public async Task Records_ShouldRenderUnreadableAmountInsteadOfZero()
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            var detail = CreateDetail(
                entryId,
                kind: AggregateDeviationKind.Unreadable,
                dateKind: null,
                period: null,
                periodStart: null,
                previousAmount: null,
                rawValue: "12x3",
                newAmount: null,
                difference: null);
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([detail]);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            var record = Assert.Single(vm.Records);
            var cells = record.Cells;
            Assert.Equal("nicht lesbar", cells[0].Text);
            Assert.Equal("nicht lesbar", cells[1].Text);
            Assert.Equal("nicht lesbar", cells[2].Text);
            Assert.Equal("Nicht lesbar", cells[3].Text);
            Assert.Equal("nicht lesbar (gespeicherter Wert: 12x3)", cells[4].Text);
            Assert.Equal("nicht lesbar", cells[5].Text);
            Assert.Equal("nicht lesbar", cells[6].Text);
            // evidence rows must never look deactivated: no cell is dimmed, the row is highlighted instead
            Assert.DoesNotContain(cells, c => c.Muted);
            Assert.Equal("evidence-row", record.CssClass);
            Assert.DoesNotContain(cells, c => c.Text == "0" || c.Text == "0,00 €");
        });

    /// <summary>
    /// Verifies that dimensions and deviation kinds use localized enum texts when their member names
    /// are known.
    /// </summary>
    [Fact]
    public async Task Records_ShouldLocalizeKnownEnumMemberNames()
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([CreateDetail(entryId)]);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            var cells = Assert.Single(vm.Records).Cells;
            Assert.Equal("Buchungsdatum", cells[0].Text);
            Assert.Equal("Monat", cells[1].Text);
            Assert.Equal("Fehlend", cells[3].Text);
        });

    /// <summary>
    /// Verifies the asymmetric missing/surplus presentation: fields that do not exist by definition
    /// are rendered as a dash rather than as unreadable values.
    /// </summary>
    /// <param name="kind">Art der Aggregatabweichung im Testfall.</param>
    /// <param name="expectedPrevious">Erwartete formatierte Anzeige des vorherigen Betrags.</param>
    /// <param name="expectedNew">Erwartete formatierte Anzeige des neuen Betrags.</param>
    /// <param name="expectedDifference">Erwartete formatierte Differenzanzeige.</param>
    [Theory]
    [InlineData(AggregateDeviationKind.Missing, "-", "120,00 €", "-")]
    [InlineData(AggregateDeviationKind.Surplus, "100,00 €", "-", "-")]
    public async Task Records_ShouldUseDashForStructurallyAbsentAmounts(
        AggregateDeviationKind kind,
        string expectedPrevious,
        string expectedNew,
        string expectedDifference)
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            var detail = CreateDetail(
                entryId,
                kind: kind,
                previousAmount: kind == AggregateDeviationKind.Missing ? null : 100m,
                newAmount: kind == AggregateDeviationKind.Surplus ? null : 120m,
                difference: null);
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([detail]);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            var cells = Assert.Single(vm.Records).Cells;
            Assert.Equal(expectedPrevious, cells[4].Text);
            Assert.Equal(expectedNew, cells[5].Text);
            Assert.Equal(expectedDifference, cells[6].Text);
        });

    /// <summary>
    /// Verifies the small-viewport completeness contract: every regular cell of a detail row,
    /// including all three amount representations, is exposed exactly once in the specialized mobile
    /// rows because the generic mobile fallback would stop after four columns and hide every amount.
    /// </summary>
    [Fact]
    public async Task Records_ShouldExposeAllValuesInMobileRows_ForSmallViewports()
        => await RunWithGermanCultureAsync(async () =>
        {
            var entryId = Guid.NewGuid();
            var api = new Mock<IApiClient>();
            api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([CreateDetail(entryId)]);

            var vm = CreateViewModel(api, entryId);
            await vm.InitializeAsync();

            var record = Assert.Single(vm.Records);
            Assert.NotNull(record.MobileRows);
            var mobileCells = record.MobileRows!.SelectMany(row => row.Cells).ToList();
            Assert.Equal(record.Cells.Count, mobileCells.Count);
            foreach (var cell in record.Cells)
            {
                Assert.Contains(cell, mobileCells.Select(mobile => mobile.Cell));
            }
            Assert.All(mobileCells, mobile => Assert.False(string.IsNullOrWhiteSpace(mobile.Label)));
        });

    /// <summary>
    /// Verifies the detail-context contract (usability review finding 2): the view model loads the
    /// owning protocol entry alongside the period values and exposes it as an embedded context panel
    /// before the list, so the detail page names the affected account.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadEntryAndExposeContextPanelBeforeList()
    {
        var entryId = Guid.NewGuid();
        var api = new Mock<IApiClient>();
        var entry = CreateEntry(entryId);
        api.Setup(a => a.AccountReconciliation_GetEntryAsync(entryId, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
        api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateDetail(entryId)]);

        var vm = CreateViewModel(api, entryId);
        await vm.InitializeAsync();

        Assert.Same(entry, vm.Entry);
        api.Verify(a => a.AccountReconciliation_GetEntryAsync(entryId, It.IsAny<CancellationToken>()), Times.Once);

        var spec = Assert.Single(vm.GetEmbeddedPanelSpecs(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.BeforeList));
        Assert.Equal(typeof(FinanceManager.Web.Components.Accounts.AccountReconciliationEntryContext), spec.ComponentType);
        Assert.Same(entry, spec.Parameters?["Entry"]);
    }

    /// <summary>
    /// Verifies that no context panel is offered while the entry could not be loaded (missing or
    /// foreign entry), because a panel without a verified account context would be misleading.
    /// </summary>
    [Fact]
    public async Task EmbeddedPanels_ShouldBeEmpty_WhenEntryIsMissing()
    {
        var entryId = Guid.NewGuid();
        var api = new Mock<IApiClient>();
        api.Setup(a => a.AccountReconciliation_GetEntryAsync(entryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountReconciliationEntryDto?)null);
        api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<AccountReconciliationAggregateEntryDto>?)null);

        var vm = CreateViewModel(api, entryId);
        await vm.InitializeAsync();

        Assert.Null(vm.Entry);
        Assert.Empty(vm.GetEmbeddedPanelSpecs(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.BeforeList));
    }

    /// <summary>
    /// Verifies that every desktop column width of the detail table uses a registered finite width
    /// token and that the percentages sum to at most 100 (usability review finding 1: the previously
    /// unregistered 16% width silently dropped the width class in the fixed-layout table).
    /// </summary>
    [Fact]
    public async Task Columns_ShouldUseRegisteredTokensWithinHundredPercent()
    {
        var entryId = Guid.NewGuid();
        var api = new Mock<IApiClient>();
        api.Setup(a => a.AccountReconciliation_ListAggregatesAsync(entryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateDetail(entryId)]);

        var vm = CreateViewModel(api, entryId);
        await vm.InitializeAsync();

        var columns = vm.Columns!;
        var total = 0m;
        foreach (var column in columns)
        {
            Assert.False(string.IsNullOrWhiteSpace(column.Width));
            Assert.NotNull(FinanceManager.Web.ViewModels.Common.FmWidthTokens.GetColumnWidthClass(column.Width));
            Assert.EndsWith("%", column.Width, StringComparison.Ordinal);
            total += decimal.Parse(column.Width!.TrimEnd('%'), CultureInfo.InvariantCulture);
        }
        Assert.True(total <= 100m, $"The column widths sum to {total}% and must not exceed 100%.");
    }

    /// <summary>
    /// Verifies the protocol-detail ribbon contract: exactly one navigation group at position zero
    /// with only the back action.
    /// </summary>
    [Fact]
    public void Ribbon_ShouldContainOnlyBackNavigationAtPositionZero()
    {
        var api = new Mock<IApiClient>();
        var vm = CreateViewModel(api, Guid.NewGuid());

        var localizer = new PagesStringLocalizer();
        var registers = vm.GetRibbon(localizer);

        var register = Assert.Single(registers!);
        var tab = Assert.Single(register.Tabs!);
        Assert.Equal(0, tab.Sort);
        Assert.Equal(localizer["Ribbon_Group_Navigation"].Value, tab.Title);
        var action = Assert.Single(tab.Items);
        Assert.Equal("Back", action.Id);
        Assert.True(action.MobileShortcut);
    }

    private static AccountReconciliationAggregateListViewModel CreateViewModel(Mock<IApiClient> api, Guid entryId)
        => new(ViewModelTestServices.Create(api.Object), entryId);

    private static AccountReconciliationEntryDto CreateEntry(Guid id, string accountName = "Girokonto")
        => new(
            id,
            Guid.NewGuid(),
            accountName,
            100m,
            null,
            120m,
            20m,
            0,
            1,
            0,
            0,
            null,
            AccountReconciliationBaselineSource.Existing,
            AccountReconciliationEntryStatus.Completed,
            DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow,
            20m);

    private static AccountReconciliationAggregateEntryDto CreateDetail(
        Guid entryId,
        AggregateDeviationKind kind = AggregateDeviationKind.Missing,
        string? dateKind = "Booking",
        string? period = "Month",
        DateTime? periodStart = null,
        decimal? previousAmount = null,
        string? rawValue = null,
        decimal? newAmount = 120m,
        decimal? difference = null)
        => new(
            Guid.NewGuid(),
            entryId,
            dateKind,
            period,
            periodStart,
            kind,
            previousAmount,
            rawValue,
            newAmount,
            difference);

    private static async Task RunWithGermanCultureAsync(Func<Task> action)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        var german = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentCulture = german;
        CultureInfo.CurrentUICulture = german;
        try
        {
            await action();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
