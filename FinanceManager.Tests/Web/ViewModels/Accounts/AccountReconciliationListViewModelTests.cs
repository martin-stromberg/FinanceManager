using System.Globalization;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Accounts;
using FinanceManager.Web.ViewModels.Common;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Accounts;

/// <summary>
/// Tests the read-only account reconciliation protocol list: paging, nullable-value presentation,
/// ribbon restrictions, navigation targets and the embedded run summary.
/// </summary>
public sealed class AccountReconciliationListViewModelTests
{
    /// <summary>
    /// Verifies that initialization loads the run header and the first protocol-entry page while both
    /// filter kinds stay disabled and the reconciliation background task remains visible.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadRunAndFirstEntryPage()
    {
        var api = new Mock<IApiClient>();
        var run = CreateRun();
        var entry = CreateEntry();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(run);
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([entry]);

        var vm = CreateViewModel(api);
        await vm.InitializeAsync();

        Assert.True(vm.Loaded);
        Assert.Same(run, vm.Run);
        Assert.Single(vm.Items);
        Assert.Equal(entry.Id, vm.Items[0].Id);
        Assert.False(vm.AllowRangeFiltering);
        Assert.False(vm.AllowSearchFiltering);
        Assert.Equal([BackgroundTaskType.AccountReconciliation], vm.VisibleBackgroundTaskTypes);
        api.Verify(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that a full first page enables infinite loading and that the next page is requested
    /// with the advanced skip value without discarding existing rows.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_ShouldAppendSecondPageWithAdvancedSkip()
    {
        var api = new Mock<IApiClient>();
        var firstPage = Enumerable.Range(0, 50).Select(_ => CreateEntry()).ToList();
        var secondEntry = CreateEntry();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(50, 50, It.IsAny<CancellationToken>())).ReturnsAsync([secondEntry]);

        var vm = CreateViewModel(api);
        await vm.InitializeAsync();
        Assert.True(vm.CanLoadMore);

        await vm.LoadMoreAsync();

        Assert.Equal(51, vm.Items.Count);
        Assert.Equal(secondEntry.Id, vm.Items[^1].Id);
        Assert.False(vm.CanLoadMore);
        api.Verify(a => a.AccountReconciliation_ListEntriesAsync(50, 50, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that a missing run is a legitimate empty state rather than an error and that no
    /// entry page is requested in that case.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldKeepEmptyState_WhenNoRunExists()
    {
        var api = new Mock<IApiClient>();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync((AccountReconciliationRunDto?)null);

        var vm = CreateViewModel(api);
        await vm.InitializeAsync();

        Assert.True(vm.Loaded);
        Assert.Null(vm.Run);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
        Assert.False(vm.HasLoadError);
        api.Verify(a => a.AccountReconciliation_ListEntriesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies the core financial-data rule for the list: unreadable values are rendered with their
    /// raw evidence or as unreadable/not computable text and are never silently replaced by zero.
    /// </summary>
    [Fact]
    public async Task Records_ShouldRenderUnreadableValuesInsteadOfZero()
        => await RunWithGermanCultureAsync(async () =>
        {
            var api = new Mock<IApiClient>();
            var entry = CreateEntry(
                previousBalance: null,
                previousBalanceRaw: "1x2x3",
                newBalance: null,
                difference: null);
            api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
            api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([entry]);

            var vm = CreateViewModel(api);
            await vm.InitializeAsync();

            var record = Assert.Single(vm.Records);
            var cells = record.Cells;
            Assert.Equal("nicht lesbar (gespeicherter Wert: 1x2x3)", cells[2].Text);
            Assert.Equal("nicht abgleichbar", cells[3].Text);
            Assert.Equal("nicht lesbar", cells[4].Text);
            // evidence rows must never look deactivated: no cell is dimmed, the row is highlighted instead
            Assert.DoesNotContain(cells, c => c.Muted);
            Assert.Equal("evidence-row", record.CssClass);
            Assert.DoesNotContain(cells.Take(5), c => c.Text == "0" || c.Text == "0,00 €");
        });

    /// <summary>
    /// Verifies that rows without unreadable or not computable values carry no evidence highlight
    /// and no muted cells either.
    /// </summary>
    [Fact]
    public async Task Records_ShouldNotHighlightReadableRows()
    {
        var api = new Mock<IApiClient>();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([CreateEntry()]);

        var vm = CreateViewModel(api);
        await vm.InitializeAsync();

        var record = Assert.Single(vm.Records);
        Assert.Null(record.CssClass);
        Assert.DoesNotContain(record.Cells, c => c.Muted);
    }

    /// <summary>
    /// Verifies the desktop readability contract of the protocol table (usability review finding 1):
    /// the overview is limited to the scannable columns, every width uses a registered finite width
    /// token and the percentages sum to at most 100 so fixed-layout cells stay readable at 1280 px.
    /// The deviation counts remain available in the mobile rows and in the detail context header.
    /// </summary>
    [Fact]
    public async Task Columns_ShouldUseRegisteredTokensWithinHundredPercent()
    {
        var api = new Mock<IApiClient>();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([CreateEntry()]);

        var vm = CreateViewModel(api);
        await vm.InitializeAsync();

        var columns = vm.Columns!;
        Assert.Equal(7, columns.Count);
        var total = 0m;
        foreach (var column in columns)
        {
            Assert.False(string.IsNullOrWhiteSpace(column.Width));
            Assert.NotNull(FmWidthTokens.GetColumnWidthClass(column.Width));
            Assert.EndsWith("%", column.Width, StringComparison.Ordinal);
            total += decimal.Parse(column.Width!.TrimEnd('%'), CultureInfo.InvariantCulture);
        }
        Assert.True(total <= 100m, $"The column widths sum to {total}% and must not exceed 100%.");
        // exactly the account-scanning columns, no deviation-count columns on the desktop table
        Assert.Equal(
            ["account", "source", "previous", "new", "difference", "status", "captured"],
            columns.Select(c => c.Key).ToArray());
    }

    /// <summary>
    /// Verifies enum labels and the unnamed-account fallback are resolved from German resources.
    /// </summary>
    [Fact]
    public async Task Records_ShouldLocalizeEnumsAndUnnamedAccount()
        => await RunWithGermanCultureAsync(async () =>
        {
            var api = new Mock<IApiClient>();
            var entry = CreateEntry(accountName: string.Empty, baselineSource: AccountReconciliationBaselineSource.InterruptedRestore);
            api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
            api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([entry]);

            var vm = CreateViewModel(api);
            await vm.InitializeAsync();

            var cells = Assert.Single(vm.Records).Cells;
            Assert.Equal("Unbenanntes Konto", cells[0].Text);
            Assert.Equal("Unterbrochene Wiederherstellung", cells[1].Text);
            Assert.Equal("Abgeschlossen", cells[5].Text);
        });

    /// <summary>
    /// Verifies that row navigation remains relative (PathBase-safe), targets the period-value detail
    /// route and carries an encoded back target.
    /// </summary>
    [Fact]
    public void GetNavigateUrl_ShouldReturnRelativeDetailUrlWithBackTarget()
    {
        var entryId = Guid.NewGuid();
        var item = AccountReconciliationListItem.FromDto(CreateEntry(id: entryId), "http://localhost/list/accounts/reconciliation?back=http%3A%2F%2Flocalhost%2Flist%2Faccounts");

        var url = item.GetNavigateUrl();

        Assert.StartsWith($"list/accounts/reconciliation/{entryId}?back=", url, StringComparison.Ordinal);
        Assert.False(url.StartsWith('/', StringComparison.Ordinal), "The detail navigation target must stay relative for PathBase hosting.");
        Assert.Contains("back=http", url, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies the small-viewport completeness contract: every regular desktop cell of a protocol row
    /// plus the four deviation counts the slim desktop table no longer shows — eleven values in total —
    /// is exposed in the specialized mobile rows because the generic mobile fallback would stop after
    /// four columns and hide most of this evidence. Only the account-name cell stays intentionally
    /// label-free as the card title.
    /// </summary>
    [Fact]
    public async Task Records_ShouldExposeAllValuesInMobileRows_ForSmallViewports()
        => await RunWithGermanCultureAsync(async () =>
        {
            var api = new Mock<IApiClient>();
            api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateRun());
            api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([CreateEntry()]);

            var vm = CreateViewModel(api);
            await vm.InitializeAsync();

            var record = Assert.Single(vm.Records);
            Assert.NotNull(record.MobileRows);
            var mobileCells = record.MobileRows!.SelectMany(row => row.Cells).ToList();
            // 7 desktop values + 4 deviation counts the desktop overview deliberately no longer shows
            Assert.Equal(record.Cells.Count + 4, mobileCells.Count);
            foreach (var cell in record.Cells)
            {
                Assert.Contains(cell, mobileCells.Select(mobile => mobile.Cell));
            }
            // the deviation counts keep their localized column titles as mobile labels
            var labels = mobileCells.Select(mobile => mobile.Label).Where(label => !string.IsNullOrWhiteSpace(label)).ToList();
            foreach (var key in new[] { "List_Th_Reconciliation_WrongAggregates", "List_Th_Reconciliation_MissingAggregates", "List_Th_Reconciliation_SurplusAggregates", "List_Th_Reconciliation_UnreadableAggregates" })
            {
                Assert.Contains(labels, label => label == new PagesStringLocalizer()[key].Value);
            }
            Assert.All(mobileCells.Skip(1), mobile => Assert.False(string.IsNullOrWhiteSpace(mobile.Label)));
        });

    /// <summary>
    /// Verifies the protocol ribbon contract: exactly one navigation group at position zero with only
    /// the back action, independent of an explicit query-string back target.
    /// </summary>
    [Fact]
    public void Ribbon_ShouldContainOnlyBackNavigationAtPositionZero()
    {
        var api = new Mock<IApiClient>();
        var vm = CreateViewModel(api);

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

    /// <summary>
    /// Verifies that the run summary is embedded after the list and receives the run header plus a
    /// snapshot of the loaded entries as parameter objects.
    /// </summary>
    [Fact]
    public async Task EmbeddedPanels_ShouldExposeSummaryAfterList()
    {
        var api = new Mock<IApiClient>();
        var run = CreateRun();
        var entry = CreateEntry();
        api.Setup(a => a.AccountReconciliation_GetRunAsync(It.IsAny<CancellationToken>())).ReturnsAsync(run);
        api.Setup(a => a.AccountReconciliation_ListEntriesAsync(0, 50, It.IsAny<CancellationToken>())).ReturnsAsync([entry]);
        var vm = CreateViewModel(api);
        await vm.InitializeAsync();

        var spec = Assert.Single(vm.GetEmbeddedPanelSpecs(EmbeddedPanelPosition.AfterList));

        Assert.Equal(typeof(AccountReconciliationSummary), spec.ComponentType);
        Assert.Same(run, spec.Parameters?["Run"]);
        var entries = Assert.IsType<List<AccountReconciliationListItem>>(spec.Parameters?["Entries"]);
        Assert.Equal(entry.Id, Assert.Single(entries).Id);
        Assert.Empty(vm.GetEmbeddedPanelSpecs(EmbeddedPanelPosition.AfterRibbon));
    }

    private static AccountReconciliationListViewModel CreateViewModel(Mock<IApiClient> api)
        => new(ViewModelTestServices.Create(api.Object));

    private static AccountReconciliationRunDto CreateRun(
        int accountCount = 1,
        int unresolvedAccountCount = 0,
        DateTime? restoreStartedUtc = null)
        => new(
            Guid.NewGuid(),
            AccountReconciliationStatus.Completed,
            1,
            restoreStartedUtc,
            DateTime.UtcNow.AddMinutes(-3),
            DateTime.UtcNow,
            accountCount,
            0,
            0,
            unresolvedAccountCount,
            null);

    private static AccountReconciliationEntryDto CreateEntry(
        Guid? id = null,
        string accountName = "Girokonto",
        decimal? previousBalance = 100m,
        string? previousBalanceRaw = null,
        decimal? newBalance = 120m,
        decimal? difference = 20m,
        AccountReconciliationBaselineSource baselineSource = AccountReconciliationBaselineSource.Existing,
        AccountReconciliationEntryStatus status = AccountReconciliationEntryStatus.Completed)
        => new(
            id ?? Guid.NewGuid(),
            Guid.NewGuid(),
            accountName,
            previousBalance,
            previousBalanceRaw,
            newBalance,
            difference,
            0,
            0,
            0,
            0,
            null,
            baselineSource,
            status,
            DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow,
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
