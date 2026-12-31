using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for the read-only account reconciliation protocol HTTP contract:
/// owner filtering at all three endpoints, paging validation, unreadable values transported
/// as null instead of a wrong numeric zero, and invisibility towards other users and administrators.
/// </summary>
public sealed class ApiClientAccountReconciliationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientAccountReconciliationTests"/> class.
    /// </summary>
    /// <param name="factory">The factory.</param>
    public ApiClientAccountReconciliationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private FinanceManager.Shared.ApiClient CreateClient()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private async Task<(FinanceManager.Shared.ApiClient Api, Guid UserId)> RegisterUserAsync(string prefix)
    {
        var api = CreateClient();
        var username = $"{prefix}_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: "Europe/Berlin"), TestContext.Current.CancellationToken);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userId = await db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);
        return (api, userId);
    }

    private async Task<(AccountReconciliationRun Run, AccountReconciliationEntry EntryWithDeviation, AccountReconciliationEntry EntryClean)> SeedProtocolAsync(Guid userId, int entryCount = 2)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var run = new AccountReconciliationRun(userId);
        db.AccountReconciliationRuns.Add(run);
        run.Start();

        var entries = new List<AccountReconciliationEntry>();
        for (var i = 0; i < entryCount; i++)
        {
            var deviating = i == 0;
            var entry = new AccountReconciliationEntry(
                userId,
                run.Id,
                Guid.NewGuid(),
                deviating ? "Abweichendes Konto" : $"Konsistentes Konto {i:00}",
                previousBalance: deviating ? 100m : 50m,
                previousBalanceRaw: null,
                newBalance: deviating ? 130m : 50m,
                baselineSource: AccountReconciliationBaselineSource.Existing,
                wrongAggregateCount: deviating ? 1 : 0,
                missingAggregateCount: 0,
                surplusAggregateCount: 0,
                unreadableAggregateCount: deviating ? 1 : 0,
                largestAggregateDifference: deviating ? 42m : null);
            entry.Complete(deviating ? 30m : 0m);
            entries.Add(entry);

            if (deviating)
            {
                db.AccountReconciliationAggregateEntries.Add(new AccountReconciliationAggregateEntry(
                    userId,
                    entry.Id,
                    AggregateDateKind.Booking,
                    AggregatePeriod.Month,
                    new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    AggregateDeviationKind.WrongAmount,
                    previousAmount: 10m,
                    rawValue: null,
                    newAmount: 52m));
                // unreadable detail: dimensions and amounts are null, only the raw evidence remains
                db.AccountReconciliationAggregateEntries.Add(new AccountReconciliationAggregateEntry(
                    userId,
                    entry.Id,
                    null,
                    null,
                    null,
                    AggregateDeviationKind.Unreadable,
                    previousAmount: null,
                    rawValue: "not-a-decimal",
                    newAmount: null));
            }
        }

        db.AccountReconciliationEntries.AddRange(entries);
        run.Complete(entryCount, 1, 2, 0);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (run, entries[0], entries.Count > 1 ? entries[1] : entries[0]);
    }

    /// <summary>
    /// All three endpoints require authentication.
    /// </summary>
    [Fact]
    public async Task ReconciliationEndpoints_Unauthenticated_Return401()
    {
        using var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var entryId = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("api/accounts/reconciliation", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("api/accounts/reconciliation/entries", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync($"api/accounts/reconciliation/entries/{entryId}/aggregates", TestContext.Current.CancellationToken)).StatusCode);
    }

    /// <summary>
    /// A user without a reconciliation run receives null from the client and an empty entries page.
    /// </summary>
    [Fact]
    public async Task GetRun_ShouldReturnNull_WhenUserHasNoRun()
    {
        var (api, _) = await RegisterUserAsync("recon_norun");

        var run = await api.AccountReconciliation_GetRunAsync(TestContext.Current.CancellationToken);
        var entries = await api.AccountReconciliation_ListEntriesAsync(0, 50, TestContext.Current.CancellationToken);

        Assert.Null(run);
        Assert.Empty(entries);
    }

    /// <summary>
    /// The run endpoint returns the persisted run state of the current user.
    /// </summary>
    [Fact]
    public async Task GetRun_ShouldReturnOwnRun_WhenRunExists()
    {
        var (api, userId) = await RegisterUserAsync("recon_run");
        var (run, _, _) = await SeedProtocolAsync(userId);

        var dto = await api.AccountReconciliation_GetRunAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.Equal(run.Id, dto!.Id);
        Assert.Equal(AccountReconciliationStatus.Completed, dto.Status);
        Assert.Equal(2, dto.AccountCount);
        Assert.Equal(1, dto.BalanceDeviationCount);
        Assert.Equal(2, dto.AggregateDeviationCount);
        Assert.Equal(0, dto.UnresolvedAccountCount);
        Assert.NotNull(dto.StartedUtc);
        Assert.NotNull(dto.FinishedUtc);
    }

    /// <summary>
    /// The entries endpoint returns only the entries of the current user, deviations first,
    /// honors paging, and transports values exactly as captured.
    /// </summary>
    [Fact]
    public async Task GetEntries_ShouldReturnOnlyOwnData_WhenUsersDiffer()
    {
        var (api, userId) = await RegisterUserAsync("recon_entries");
        var (otherApi, otherUserId) = await RegisterUserAsync("recon_entries_other");
        var (_, entryWithDeviation, entryClean) = await SeedProtocolAsync(userId);
        await SeedProtocolAsync(otherUserId);

        var page = await api.AccountReconciliation_ListEntriesAsync(0, 50, TestContext.Current.CancellationToken);

        Assert.Equal(2, page.Count);
        // accounts with deviations come first
        Assert.Equal(entryWithDeviation.Id, page[0].Id);
        Assert.Equal(entryClean.Id, page[1].Id);
        Assert.Equal("Abweichendes Konto", page[0].AccountName);
        Assert.Equal(100m, page[0].PreviousBalance);
        Assert.Equal(130m, page[0].NewBalance);
        Assert.Equal(30m, page[0].Difference);
        Assert.Equal(30m, page[0].AppliedBalanceDelta);
        Assert.Equal(1, page[0].WrongAggregateCount);
        Assert.Equal(1, page[0].UnreadableAggregateCount);
        Assert.Equal(AccountReconciliationBaselineSource.Existing, page[0].BaselineSource);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, page[0].Status);
        Assert.DoesNotContain(page, e => e.AccountName.StartsWith("Fremd", StringComparison.Ordinal));

        // paging: first page of size 1 holds the deviation, second page the remainder
        var firstPage = await api.AccountReconciliation_ListEntriesAsync(0, 1, TestContext.Current.CancellationToken);
        var secondPage = await api.AccountReconciliation_ListEntriesAsync(1, 1, TestContext.Current.CancellationToken);
        Assert.Single(firstPage);
        Assert.Single(secondPage);
        Assert.Equal(entryWithDeviation.Id, firstPage[0].Id);
        Assert.Equal(entryClean.Id, secondPage[0].Id);
        Assert.Empty(await api.AccountReconciliation_ListEntriesAsync(2, 1, TestContext.Current.CancellationToken));

        // the foreign entry is invisible in the other user's own list
        var otherPage = await otherApi.AccountReconciliation_ListEntriesAsync(0, 50, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(otherPage, e => e.Id == entryWithDeviation.Id);
    }

    /// <summary>
    /// Invalid paging parameters are rejected with HTTP 400.
    /// </summary>
    [Fact]
    public async Task GetEntries_ShouldReturn400_WhenPagingIsInvalid()
    {
        var (api, _) = await RegisterUserAsync("recon_paging");

        await Assert.ThrowsAnyAsync<Exception>(() => api.AccountReconciliation_ListEntriesAsync(-1, 10, TestContext.Current.CancellationToken));
        Assert.Equal("Err_Invalid_Paging", api.LastErrorCode);
        await Assert.ThrowsAnyAsync<Exception>(() => api.AccountReconciliation_ListEntriesAsync(0, 0, TestContext.Current.CancellationToken));
        Assert.Equal("Err_Invalid_Paging", api.LastErrorCode);
        await Assert.ThrowsAnyAsync<Exception>(() => api.AccountReconciliation_ListEntriesAsync(0, 201, TestContext.Current.CancellationToken));
        Assert.Equal("Err_Invalid_Paging", api.LastErrorCode);
    }

    /// <summary>
    /// The aggregates endpoint returns the deviation details of an own entry; unreadable values
    /// are transported as null with their raw evidence, never as a numeric zero.
    /// </summary>
    [Fact]
    public async Task GetAggregates_ShouldTransportUnreadableAsNull_WhenValueIsUnreadable()
    {
        var (api, userId) = await RegisterUserAsync("recon_aggs");
        var (_, entryWithDeviation, entryClean) = await SeedProtocolAsync(userId);

        var details = await api.AccountReconciliation_ListAggregatesAsync(entryWithDeviation.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(details);
        Assert.Equal(2, details!.Count);

        var wrong = Assert.Single(details, d => d.Kind == AggregateDeviationKind.WrongAmount);
        Assert.Equal("Booking", wrong.DateKind);
        Assert.Equal("Month", wrong.Period);
        Assert.Equal(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), wrong.PeriodStart);
        Assert.Equal(10m, wrong.PreviousAmount);
        Assert.Equal(52m, wrong.NewAmount);
        Assert.Equal(42m, wrong.Difference);
        Assert.Null(wrong.RawValue);

        var unreadable = Assert.Single(details, d => d.Kind == AggregateDeviationKind.Unreadable);
        Assert.Null(unreadable.DateKind);
        Assert.Null(unreadable.Period);
        Assert.Null(unreadable.PeriodStart);
        Assert.Null(unreadable.PreviousAmount);
        Assert.Null(unreadable.NewAmount);
        Assert.Null(unreadable.Difference);
        Assert.Equal("not-a-decimal", unreadable.RawValue);

        // an own entry without corrections yields an empty, but existing list
        var emptyDetails = await api.AccountReconciliation_ListAggregatesAsync(entryClean.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(emptyDetails);
        Assert.Empty(emptyDetails!);
    }

    /// <summary>
    /// Details of a foreign or missing entry are answered with null (HTTP 404); run and entries
    /// of another user are never visible, also not for an administrator.
    /// </summary>
    [Fact]
    public async Task GetAggregates_ShouldReturn404_WhenEntryIsForeignOrMissing()
    {
        var (api, userId) = await RegisterUserAsync("recon_owner");
        var (otherApi, _) = await RegisterUserAsync("recon_foreign");
        var (_, entryWithDeviation, _) = await SeedProtocolAsync(userId);

        // foreign user: no details, no visibility of the entry
        Assert.Null(await otherApi.AccountReconciliation_ListAggregatesAsync(entryWithDeviation.Id, TestContext.Current.CancellationToken));
        // missing entry: same ambiguous answer for the owner himself
        Assert.Null(await api.AccountReconciliation_ListAggregatesAsync(Guid.NewGuid(), TestContext.Current.CancellationToken));

        // administrator: owns no reconciliation data of the user at any endpoint
        var adminApi = CreateClient();
        await adminApi.Auth_LoginAsync(new LoginRequest(TestWebApplicationFactory.BootstrapAdminUsername, TestWebApplicationFactory.BootstrapAdminPassword, null, null), TestContext.Current.CancellationToken);
        Assert.Null(await adminApi.AccountReconciliation_ListAggregatesAsync(entryWithDeviation.Id, TestContext.Current.CancellationToken));
        var adminEntries = await adminApi.AccountReconciliation_ListEntriesAsync(0, 200, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(adminEntries, e => e.Id == entryWithDeviation.Id);
        var adminRun = await adminApi.AccountReconciliation_GetRunAsync(TestContext.Current.CancellationToken);
        Assert.True(adminRun == null || adminRun.Id != (await api.AccountReconciliation_GetRunAsync(TestContext.Current.CancellationToken))!.Id);
    }
}
