using System.Globalization;
using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Postings;
using FinanceManager.Web.ViewModels.Postings.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Unit tests for the proportional column-width budgets of the list view models that were
/// converted from <c>rem</c> to <c>%</c> widths (<see cref="BasePostingsListViewModel"/>,
/// <see cref="SecurityPostingsListViewModel"/> and <see cref="StatementDraftEntriesListViewModel"/>).
/// Under <c>table-layout: fixed</c> the columns without a specified width receive the remaining
/// proportional share, so the specified percent widths must never sum above 100 percent.
/// </summary>
public sealed class ListColumnWidthSumTests
{
    /// <summary>Localizer backed by key echoing; every lookup returns its key name.</summary>
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    /// <summary>
    /// View models whose column widths were converted from <c>rem</c> to <c>%</c>, each paired with
    /// a factory that resolves the populated column set (<c>BasePostingsListViewModel</c> is
    /// exercised through the concrete <see cref="SavingsPlanPostingsListViewModel"/>).
    /// </summary>
    public static IEnumerable<object[]> WidthCheckedViewModels
    {
        get
        {
            yield return new object[]
            {
                "BasePostingsListViewModel",
                new Func<IServiceProvider, Task<IReadOnlyList<ListColumn>>>(sp =>
                    Task.FromResult(new SavingsPlanPostingsListViewModel(sp, Guid.NewGuid()).Columns))
            };
            yield return new object[]
            {
                "SecurityPostingsListViewModel",
                new Func<IServiceProvider, Task<IReadOnlyList<ListColumn>>>(sp =>
                    Task.FromResult(new SecurityPostingsListViewModel(sp, Guid.NewGuid()).Columns))
            };
            yield return new object[]
            {
                "StatementDraftEntriesListViewModel",
                new Func<IServiceProvider, Task<IReadOnlyList<ListColumn>>>(async sp =>
                {
                    var vm = new StatementDraftEntriesListViewModel(sp, Guid.NewGuid());
                    // Columns are assigned inside BuildRecords, which LoadAsync triggers even when
                    // the (unconfigured) draft API call fails.
                    await vm.LoadAsync();
                    return vm.Columns;
                })
            };
        }
    }

    /// <summary>
    /// The sum of all percent-specified column widths must stay at or below 100 percent so the
    /// width-less columns keep a positive proportional share under <c>table-layout: fixed</c>.
    /// </summary>
    /// <param name="viewModelName">Display name of the view model under test.</param>
    /// <param name="getColumns">Factory resolving the populated column set of the view model.</param>
    [Theory]
    [MemberData(nameof(WidthCheckedViewModels))]
    public async Task ColumnWidths_SpecifiedSumAtMost100Percent(string viewModelName, Func<IServiceProvider, Task<IReadOnlyList<ListColumn>>> getColumns)
    {
        var columns = await getColumns(CreateServiceProvider());

        var specifiedSum = columns
            .Where(c => !string.IsNullOrWhiteSpace(c.Width) && c.Width.Trim().EndsWith("%", StringComparison.Ordinal))
            .Sum(c => decimal.Parse(c.Width!.Trim().TrimEnd('%'), CultureInfo.InvariantCulture));

        Assert.True(specifiedSum <= 100m, $"{viewModelName}: specified % column widths sum to {specifiedSum}%, leaving no share for width-less columns");
    }

    private static IServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        services.AddSingleton(new Mock<IApiClient>().Object);
        return services.BuildServiceProvider();
    }
}
