using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers the localized status display of the statement-draft entries table: the desktop cell
/// built by <c>BuildRecords</c>, the quick-edit accessor <see cref="StatementDraftEntriesListViewModel.GetStatusText"/>,
/// the resource fallback to the enum name, and the mobile status row that remains limited to
/// <see cref="StatementDraftEntryStatus.Open"/>. Uses the real <see cref="PagesStringLocalizer"/>
/// against the compiled <c>Pages*.resx</c> resources under pinned UI cultures (Issue #641).
/// </summary>
public sealed class StatementDraftEntriesListStatusTextTests
{
    private sealed class DelegateHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_responder(request));
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public string? PreferredLanguage { get; } = null;
        public bool IsAuthenticated { get; } = true;
        public bool IsAdmin { get; } = false;
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");
        protected override void NavigateToCore(string uri, bool forceLoad) { /* no-op for tests */ }
    }

    /// <summary>Localizer backed by an explicit key/value map; unknown keys report ResourceNotFound.</summary>
    private sealed class MapLocalizer<T> : IStringLocalizer<T>
    {
        private readonly IReadOnlyDictionary<string, string> _map;
        public MapLocalizer(IReadOnlyDictionary<string, string> map) => _map = map;
        public LocalizedString this[string name]
            => _map.TryGetValue(name, out var v)
                ? new LocalizedString(name, v)
                : new LocalizedString(name, name, resourceNotFound: true);
        public LocalizedString this[string name, params object[] arguments] => this[name];
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
            => _map.Select(kv => new LocalizedString(kv.Key, kv.Value));
        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }

    /// <summary>Expected localized status texts per UI culture, keyed by <see cref="StatementDraftEntryStatus"/>.</summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<StatementDraftEntryStatus, string>> ExpectedTextsByCulture =
        new Dictionary<string, IReadOnlyDictionary<StatementDraftEntryStatus, string>>
        {
            ["de-DE"] = new Dictionary<StatementDraftEntryStatus, string>
            {
                [StatementDraftEntryStatus.Open] = "Offen",
                [StatementDraftEntryStatus.Announced] = "Angekündigt",
                [StatementDraftEntryStatus.Accounted] = "Kontiert",
                [StatementDraftEntryStatus.AlreadyBooked] = "Bereits gebucht"
            },
            ["en-US"] = new Dictionary<StatementDraftEntryStatus, string>
            {
                [StatementDraftEntryStatus.Open] = "Open",
                [StatementDraftEntryStatus.Announced] = "Announced",
                [StatementDraftEntryStatus.Accounted] = "Accounted",
                [StatementDraftEntryStatus.AlreadyBooked] = "Already booked"
            }
        };

    /// <summary>Every (culture, status, expected text) pair used by the localized-text theories.</summary>
    public static IEnumerable<object[]> StatusTextTestData
    {
        get
        {
            foreach (var culture in ExpectedTextsByCulture)
            {
                foreach (var status in culture.Value)
                {
                    yield return new object[] { culture.Key, status.Key, status.Value };
                }
            }
        }
    }

    private static StatementDraftEntryDto Entry(int number, StatementDraftEntryStatus status)
        => new(
            Guid.NewGuid(),
            number,
            new DateTime(2026, 7, number),
            null,
            number * 10m,
            "EUR",
            $"Subject {number}",
            null,
            null,
            false,
            false,
            status,
            null,
            null,
            false,
            null,
            null,
            null,
            null,
            null,
            null);

    private static StatementDraftDetailDto DraftDetail(Guid draftId, IReadOnlyList<StatementDraftEntryDto> entries)
        => new(
            draftId,
            "statement.csv",
            null,
            null,
            StatementDraftStatus.Draft,
            entries.Sum(e => e.Amount),
            false,
            null,
            null,
            null,
            null,
            entries,
            null,
            null);

    private static IServiceProvider CreateServiceProvider(IStringLocalizer<Pages> pagesLocalizer, IApiClient api)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddSingleton(api);
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(TestStringLocalizer<>));
        services.AddSingleton(pagesLocalizer);
        return services.BuildServiceProvider();
    }

    private static async Task WithCultureAsync(string culture, Func<Task> body)
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previous = CultureInfo.CurrentCulture;
        try
        {
            var ci = new CultureInfo(culture);
            CultureInfo.CurrentUICulture = ci;
            CultureInfo.CurrentCulture = ci;
            await body();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static async Task<(IReadOnlyList<ListRecord> Records, IReadOnlyList<ListColumn> Columns, StatementDraftEntriesListViewModel Vm)> LoadAsync(
        StatementDraftDetailDto detail, IStringLocalizer<Pages> pagesLocalizer)
    {
        var client = new HttpClient(new DelegateHandler(req =>
        {
            if (req.Method == HttpMethod.Get && req.RequestUri!.AbsolutePath == $"/api/statement-drafts/{detail.DraftId}")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(detail), Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }))
        { BaseAddress = new Uri("http://localhost") };

        var api = new ApiClient(client);
        var sp = CreateServiceProvider(pagesLocalizer, api);
        var cardVm = new StatementDraftCardViewModel(sp);
        await cardVm.LoadAsync(detail.DraftId);

        var entriesVm = Assert.IsType<StatementDraftEntriesListViewModel>(cardVm.EmbeddedList);
        return (entriesVm.Records, entriesVm.Columns, entriesVm);
    }

    private static ListCell StatusCell(IReadOnlyList<ListColumn> columns, ListRecord record)
    {
        var index = columns.ToList().FindIndex(c => c.Key == "status");
        Assert.True(index >= 0);
        return record.Cells[index];
    }

    /// <summary>The desktop status cell built by <c>BuildRecords</c> shows the localized text for every status and culture, not the enum name.</summary>
    /// <param name="culture">The UI culture to pin while loading the entries list.</param>
    /// <param name="status">The entry status to render.</param>
    /// <param name="expectedText">The expected localized status text for <paramref name="culture"/> and <paramref name="status"/>.</param>
    [Theory]
    [MemberData(nameof(StatusTextTestData))]
    public async Task DesktopStatusCell_ShowsLocalizedText_ForEveryStatus(string culture, StatementDraftEntryStatus status, string expectedText)
    {
        await WithCultureAsync(culture, async () =>
        {
            var entry = Entry(1, status);
            var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
            var (records, columns, _) = await LoadAsync(detail, new PagesStringLocalizer());

            var cell = StatusCell(columns, records.Single());

            Assert.Equal(expectedText, cell.Text);
            if (!string.Equals(expectedText, status.ToString(), StringComparison.Ordinal))
            {
                Assert.NotEqual(status.ToString(), cell.Text);
            }
        });
    }

    /// <summary>The quick-edit accessor <c>GetStatusText</c> returns the same localized text as the desktop cell for every status and culture.</summary>
    /// <param name="culture">The UI culture to pin while loading the entries list.</param>
    /// <param name="status">The entry status to render.</param>
    /// <param name="expectedText">The expected localized status text for <paramref name="culture"/> and <paramref name="status"/>.</param>
    [Theory]
    [MemberData(nameof(StatusTextTestData))]
    public async Task QuickEditStatusText_ShowsLocalizedText_ForEveryStatus(string culture, StatementDraftEntryStatus status, string expectedText)
    {
        await WithCultureAsync(culture, async () =>
        {
            var entry = Entry(1, status);
            var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
            var (_, _, vm) = await LoadAsync(detail, new PagesStringLocalizer());

            Assert.Equal(expectedText, vm.GetStatusText(vm.Items.Single()));
        });
    }

    /// <summary>Guards the expectation maps: every <see cref="StatementDraftEntryStatus"/> member must have an expected text for every covered culture.</summary>
    [Fact]
    public void StatusTestData_CoversAllEnumMembers()
    {
        var allValues = Enum.GetValues<StatementDraftEntryStatus>().ToHashSet();
        foreach (var culture in ExpectedTextsByCulture)
        {
            Assert.Equal(allValues, culture.Value.Keys.ToHashSet());
        }
    }

    /// <summary>An <c>AlreadyBooked</c> entry keeps its muted desktop status cell and localized text; an <c>Open</c> entry is not muted.</summary>
    [Fact]
    public async Task DesktopStatusCell_AlreadyBooked_StaysMuted()
    {
        await WithCultureAsync("de-DE", async () =>
        {
            var bookedEntry = Entry(1, StatementDraftEntryStatus.AlreadyBooked);
            var openEntry = Entry(2, StatementDraftEntryStatus.Open);
            var detail = DraftDetail(Guid.NewGuid(), new[] { bookedEntry, openEntry });
            var (records, columns, _) = await LoadAsync(detail, new PagesStringLocalizer());

            var bookedRecord = records.Single(r => ((StatementDraftEntryItem)r.Item!).Status == StatementDraftEntryStatus.AlreadyBooked);
            var openRecord = records.Single(r => ((StatementDraftEntryItem)r.Item!).Status == StatementDraftEntryStatus.Open);

            var bookedCell = StatusCell(columns, bookedRecord);
            var openCell = StatusCell(columns, openRecord);

            Assert.True(bookedCell.Muted);
            Assert.Equal("Bereits gebucht", bookedCell.Text);
            Assert.False(openCell.Muted);
        });
    }

    /// <summary>Every <see cref="StatementDraftEntryStatus"/> member, for the resource-fallback theories.</summary>
    /// <returns>One <c>object[]</c> per enum member, each holding a single <see cref="StatementDraftEntryStatus"/> value.</returns>
    public static IEnumerable<object[]> AllStatuses
    {
        get
        {
            var allValues = Enum.GetValues<StatementDraftEntryStatus>();
            foreach (var status in allValues)
            {
                yield return new object[] { status };
            }
        }
    }

    /// <summary>Without a matching resource (a map localizer without status keys) the desktop status cell falls back to the enum name, without raising an error.</summary>
    /// <param name="status">The entry status to render.</param>
    [Theory]
    [MemberData(nameof(AllStatuses))]
    public async Task DesktopStatusCell_FallsBackToEnumName_WhenResourceMissing(StatementDraftEntryStatus status)
    {
        var mapLocalizer = new MapLocalizer<Pages>(new Dictionary<string, string>());
        var entry = Entry(1, status);
        var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
        var (records, columns, _) = await LoadAsync(detail, mapLocalizer);

        var cell = StatusCell(columns, records.Single());

        Assert.Equal(status.ToString(), cell.Text);
    }

    /// <summary>Without a matching resource (a map localizer without status keys) the quick-edit accessor <c>GetStatusText</c> falls back to the enum name, without raising an error.</summary>
    /// <param name="status">The entry status to render.</param>
    [Theory]
    [MemberData(nameof(AllStatuses))]
    public async Task QuickEditStatusText_FallsBackToEnumName_WhenResourceMissing(StatementDraftEntryStatus status)
    {
        var mapLocalizer = new MapLocalizer<Pages>(new Dictionary<string, string>());
        var entry = Entry(1, status);
        var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
        var (_, _, vm) = await LoadAsync(detail, mapLocalizer);

        Assert.Equal(status.ToString(), vm.GetStatusText(vm.Items.Single()));
    }

    /// <summary>The mobile card of an <c>Open</c> entry shows a status row with the localized text "Offen" under German.</summary>
    [Fact]
    public async Task MobileStatusRow_Open_ShowsLocalizedText()
    {
        await WithCultureAsync("de-DE", async () =>
        {
            var entry = Entry(1, StatementDraftEntryStatus.Open);
            var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
            var (records, _, _) = await LoadAsync(detail, new PagesStringLocalizer());

            var record = records.Single();
            Assert.NotNull(record.MobileRows);
            var statusCells = record.MobileRows!.SelectMany(r => r.Cells).Where(c => c.Label == "Status").ToList();

            Assert.Single(statusCells);
            Assert.Equal("Offen", statusCells[0].Cell.Text);
        });
    }

    /// <summary>The mobile card shows no status row at all for non-<c>Open</c> statuses (scope exclusion 1).</summary>
    /// <param name="status">The non-<c>Open</c> entry status to render.</param>
    [Theory]
    [InlineData(StatementDraftEntryStatus.Announced)]
    [InlineData(StatementDraftEntryStatus.Accounted)]
    [InlineData(StatementDraftEntryStatus.AlreadyBooked)]
    public async Task MobileStatusRow_NotShown_ForNonOpenStatus(StatementDraftEntryStatus status)
    {
        await WithCultureAsync("de-DE", async () =>
        {
            var entry = Entry(1, status);
            var detail = DraftDetail(Guid.NewGuid(), new[] { entry });
            var (records, _, _) = await LoadAsync(detail, new PagesStringLocalizer());

            var record = records.Single();
            Assert.NotNull(record.MobileRows);
            Assert.DoesNotContain(record.MobileRows!.SelectMany(r => r.Cells), c => c.Label == "Status");
        });
    }
}
