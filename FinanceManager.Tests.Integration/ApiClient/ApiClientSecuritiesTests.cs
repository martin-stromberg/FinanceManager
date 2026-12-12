using Microsoft.AspNetCore.Mvc.Testing;
using System.Text;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end tests for the securities API surface: full CRUD plus symbol attachment, price/dividend
/// history, aggregates, backfill enqueueing, archive/delete, and CSV price-import validation and
/// authorization behavior.
/// </summary>
public class ApiClientSecuritiesTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientSecuritiesTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientSecuritiesTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private Shared.ApiClient CreateClient()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return new Shared.ApiClient(http);
    }

    private async Task EnsureAuthenticatedAsync(Shared.ApiClient api)
    {
        var username = $"user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new Shared.Dtos.Users.RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Exercises the full securities lifecycle end to end - create, read, update, symbol attachment
    /// set/clear, aggregates, prices, dividends, backfill enqueueing, archive, and delete - to guard
    /// against a regression in any single step breaking the overall workflow that the securities UI relies on.
    /// </summary>
    [Fact]
    public async Task Securities_Flow_CRUD_Symbol_Prices_Aggregates_Dividends_Backfill()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // initial list and count
        var list = await api.Securities_ListAsync(ct: TestContext.Current.CancellationToken);
        Assert.NotNull(list);
        var cnt = await api.Securities_CountAsync(ct: TestContext.Current.CancellationToken);
        TestAssert.GreaterThanOrEqualTo(cnt, 0);

        // create
        var createReq = new SecurityRequest
        {
            Name = "Tesla",
            Identifier = "TSLA",
            Description = null,
            AlphaVantageCode = null,
            CurrencyCode = "USD",
            CategoryId = null
        };
        var created = await api.Securities_CreateAsync(createReq, TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        Assert.Equal("Tesla", created!.Name);

        // get
        var got = await api.Securities_GetAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(got);
        Assert.Equal(created.Id, got!.Id);

        // update
        var updateReq = new SecurityRequest
        {
            Name = "Tesla Inc.",
            Identifier = "TSLA",
            Description = "Electric vehicles",
            AlphaVantageCode = null,
            CurrencyCode = "USD",
            CategoryId = null
        };
        var updated = await api.Securities_UpdateAsync(created.Id, updateReq, TestContext.Current.CancellationToken);
        Assert.NotNull(updated);
        Assert.Equal("Tesla Inc.", updated!.Name);

        // set/clear symbol via fake attachment upload (not asserting content, just route)
        using var ms = new MemoryStream(new byte[] { 1, 2, 3 });
        var attachment = await api.Securities_UploadSymbolAsync(created.Id, ms, "logo.png", "image/png", null, TestContext.Current.CancellationToken);
        Assert.NotNull(attachment);
        var setOk = await api.Securities_SetSymbolAsync(created.Id, attachment.Id, TestContext.Current.CancellationToken);
        Assert.True(setOk);
        var clearOk = await api.Securities_ClearSymbolAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.True(clearOk);

        // aggregates
        var aggs = await api.Securities_GetAggregatesAsync(created.Id, period: "Month", take: 12, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(aggs);

        // prices
        var prices = await api.Securities_GetPricesAsync(created.Id, skip: 0, take: 10, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(prices);

        // dividends
        var dividends = await api.Securities_GetDividendsAsync(period: null, take: null, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(dividends);

        // backfill enqueue
        var info = await api.Securities_EnqueueBackfillAsync(created.Id, DateTime.UtcNow.AddYears(-1), DateTime.UtcNow, TestContext.Current.CancellationToken);
        Assert.NotNull(info);

        // archive then delete
        var archived = await api.Securities_ArchiveAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.True(archived);
        var deleted = await api.Securities_DeleteAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.True(deleted);
        var gone = await api.Securities_GetAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.Null(gone);
    }

    /// <summary>
    /// Verifies that importing valid ING CSV data returns expected counters and persists values.
    /// </summary>
    [Fact]
    public async Task Securities_ImportPrices_ShouldReturnExpectedCounters_AndPersistData()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var created = await api.Securities_CreateAsync(new SecurityRequest
        {
            Name = "MSCI World",
            Identifier = "ISIN-WORLD",
            CurrencyCode = "EUR"
        }, TestContext.Current.CancellationToken);

        await using (var initialStream = CreateIngCsvStream(
            "01.07.2026 02:00:00;42,61",
            "02.07.2026 02:00:00;42,48"))
        {
            var initial = await api.Securities_ImportPricesAsync(created.Id, initialStream, "prices.csv", "ing", "text/csv", TestContext.Current.CancellationToken);
            Assert.Equal(2, initial.Inserted);
            Assert.Equal(0, initial.Updated);
            Assert.Equal(0, initial.Unchanged);
            Assert.Equal(0, initial.Skipped);
            Assert.Empty(initial.Errors);
        }

        await using (var secondStream = CreateIngCsvStream(
            "01.07.2026 02:00:00;42,61",
            "02.07.2026 02:00:00;44,00",
            "03.07.2026 02:00:00;45,50"))
        {
            var second = await api.Securities_ImportPricesAsync(created.Id, secondStream, "prices.csv", "ing", "text/csv", TestContext.Current.CancellationToken);
            Assert.Equal(1, second.Inserted);
            Assert.Equal(1, second.Updated);
            Assert.Equal(1, second.Unchanged);
            Assert.Equal(0, second.Skipped);
            Assert.Empty(second.Errors);
        }

        var prices = await api.Securities_GetPricesAsync(created.Id, skip: 0, take: 10, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(prices);
        Assert.Equal(3, (prices!).Count());
        Assert.Equal(42.61m, prices.Single(x => x.Date.Date == new DateTime(2026, 7, 1)).Close);
        Assert.Equal(44.00m, prices.Single(x => x.Date.Date == new DateTime(2026, 7, 2)).Close);
        Assert.Equal(45.50m, prices.Single(x => x.Date.Date == new DateTime(2026, 7, 3)).Close);
    }

    /// <summary>
    /// Verifies that importing to unknown or foreign securities returns NotFound behavior.
    /// </summary>
    [Fact]
    public async Task Securities_ImportPrices_ShouldReturnNotFound_ForUnknownAndForeignSecurity()
    {
        var apiA = CreateClient();
        await EnsureAuthenticatedAsync(apiA);
        var apiB = CreateClient();
        await EnsureAuthenticatedAsync(apiB);

        var createdByA = await apiA.Securities_CreateAsync(new SecurityRequest
        {
            Name = "Private Security",
            Identifier = "ISIN-PRIVATE",
            CurrencyCode = "EUR"
        }, TestContext.Current.CancellationToken);

        await using (var unknownStream = CreateIngCsvStream("01.07.2026 02:00:00;42,61"))
        {
            var unknownCall = async () => await apiA.Securities_ImportPricesAsync(Guid.NewGuid(), unknownStream, "prices.csv");
            await Assert.ThrowsAnyAsync<HttpRequestException>(unknownCall);
        }

        await using (var foreignStream = CreateIngCsvStream("01.07.2026 02:00:00;42,61"))
        {
            var foreignCall = async () => await apiB.Securities_ImportPricesAsync(createdByA.Id, foreignStream, "prices.csv");
            await Assert.ThrowsAnyAsync<HttpRequestException>(foreignCall);
        }
    }

    /// <summary>
    /// Verifies that import endpoint returns bad request for invalid file, provider, and data-only-invalid rows.
    /// </summary>
    [Fact]
    public async Task Securities_ImportPrices_ShouldReturnBadRequest_ForInvalidInputScenarios()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var created = await api.Securities_CreateAsync(new SecurityRequest
        {
            Name = "Import Validation",
            Identifier = "ISIN-VALIDATION",
            CurrencyCode = "EUR"
        }, TestContext.Current.CancellationToken);

        await using (var emptyStream = new MemoryStream(Array.Empty<byte>()))
        {
            var emptyCall = async () => await api.Securities_ImportPricesAsync(created.Id, emptyStream, "empty.csv");
            await Assert.ThrowsAnyAsync<HttpRequestException>(emptyCall);
            Assert.Equal("Err_Invalid_File", api.LastErrorCode);
            Assert.False(string.IsNullOrWhiteSpace(api.LastError));
        }

        await using (var unsupportedProviderStream = CreateIngCsvStream("01.07.2026 02:00:00;42,61"))
        {
            var providerCall = async () => await api.Securities_ImportPricesAsync(created.Id, unsupportedProviderStream, "prices.txt", "unsupported-provider", "text/plain");
            await Assert.ThrowsAnyAsync<HttpRequestException>(providerCall);
            Assert.False(string.IsNullOrWhiteSpace(api.LastError));
        }

        await using (var invalidRowsOnlyStream = CreateIngCsvStream("not-a-date;invalid"))
        {
            var invalidImportCall = async () => await api.Securities_ImportPricesAsync(created.Id, invalidRowsOnlyStream, "prices.csv");
            await Assert.ThrowsAnyAsync<HttpRequestException>(invalidImportCall);
            Assert.Equal("Err_Invalid_Import", api.LastErrorCode);
            Assert.False(string.IsNullOrWhiteSpace(api.LastError));
        }
    }

    private static MemoryStream CreateIngCsvStream(params string[] lines)
    {
        var csv = string.Join('\n', new[] { "sep=;", "Zeit;Test Security" }.Concat(lines)) + '\n';
        return new MemoryStream(Encoding.UTF8.GetBytes(csv));
    }
}
