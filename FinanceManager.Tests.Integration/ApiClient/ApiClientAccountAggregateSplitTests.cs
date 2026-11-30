using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Shared.Dtos.Postings;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for <c>GET /api/accounts/{id}/aggregates/split</c>, the monthly
/// income/expense split series feeding the account card chart and the key-figure info box:
/// the DTO carries chronologically ascending points plus current/previous month and
/// year-to-date sums, and a missing or foreign-owned account answers 404.
/// </summary>
public sealed class ApiClientAccountAggregateSplitTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientAccountAggregateSplitTests"/> class.
    /// </summary>
    /// <param name="factory">The factory.</param>
    public ApiClientAccountAggregateSplitTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Registers a fresh user and returns the authenticated API client plus the owning user id.
    /// </summary>
    /// <returns>The authenticated API client and the id of the registered user.</returns>
    private async Task<(FinanceManager.Shared.ApiClient Api, Guid OwnerId)> CreateUserAsync()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(http);
        var username = $"split_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var owner = await db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);
        return (api, owner);
    }

    /// <summary>Seeds a giro account for the owner and returns its id.</summary>
    /// <param name="ownerId">The user that owns the account.</param>
    /// <param name="name">The account name.</param>
    /// <param name="type">The account type to assign.</param>
    /// <returns>The id of the created account.</returns>
    private async Task<Guid> CreateAccountAsync(Guid ownerId, string name, AccountType type = AccountType.Giro)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bank = new Contact(ownerId, $"Bank {name}", ContactType.Bank, null);
        db.Contacts.Add(bank);
        var account = new Account(ownerId, type, name, "DE00 0000", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return account.Id;
    }

    /// <summary>Seeds a bank posting for the account.</summary>
    /// <param name="ownerId">The user that owns the account.</param>
    /// <param name="accountId">The account the posting belongs to.</param>
    /// <param name="bookingDate">The booking date of the posting.</param>
    /// <param name="amount">The posting amount (positive = income, negative = expense).</param>
    private async Task AddPostingAsync(Guid ownerId, Guid accountId, DateTime bookingDate, decimal amount)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, bookingDate, amount));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Seeded income/expense postings of the current and previous calendar month must surface in
    /// the split response: points ascend chronologically, income is non-negative and expense
    /// non-positive per point, and the current/previous month plus year-to-date sums match the
    /// seeded amounts.
    /// </summary>
    [Fact]
    public async Task Split_ReturnsMonthlySeriesAndTotals()
    {
        var (api, ownerId) = await CreateUserAsync();
        var accountId = await CreateAccountAsync(ownerId, "Split Acc");

        var now = DateTime.UtcNow;
        // Current-month seed uses 'now' itself: a fixed day/noon of the current month is
        // future-dated on the first days of a month before noon, and future postings are
        // excluded from the summaries by the service's 'BookingDate <= now' bound.
        var current = now;
        var previous = new DateTime(now.Year, now.Month, 1, 12, 0, 0, DateTimeKind.Utc).AddMonths(-1);

        await AddPostingAsync(ownerId, accountId, current, 100m);
        await AddPostingAsync(ownerId, accountId, current, -40m);
        await AddPostingAsync(ownerId, accountId, previous, 200m);
        await AddPostingAsync(ownerId, accountId, previous, -50m);

        var split = await api.Accounts_GetAggregateSplitAsync(accountId, take: 36, ct: TestContext.Current.CancellationToken);

        split.Should().NotBeNull();
        split!.Points.Should().NotBeEmpty();
        split.Points.Select(p => p.PeriodStart).Should().BeInAscendingOrder();
        split.Points.Should().OnlyContain(p => p.Income >= 0m && p.Expense <= 0m);

        split.CurrentMonthIncome.Should().Be(100m);
        split.CurrentMonthExpense.Should().Be(-40m);
        split.PreviousMonthIncome.Should().Be(200m);
        split.PreviousMonthExpense.Should().Be(-50m);
        split.Year.Should().Be(now.Year);
        var ytdIncome = now.Month == 1 ? 100m : 300m;
        var ytdExpense = now.Month == 1 ? -40m : -90m;
        split.YearToDateIncome.Should().Be(ytdIncome);
        split.YearToDateExpense.Should().Be(ytdExpense);
    }

    /// <summary>
    /// The split endpoint requires authentication: an anonymous request answers 401.
    /// </summary>
    [Fact]
    public async Task Split_Unauthenticated_Returns401()
    {
        using var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await http.GetAsync($"/api/accounts/{Guid.NewGuid()}/aggregates/split", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// A foreign-owned account answers 404 — the split must not leak the existence of another
    /// user's account (service returns <c>null</c>, controller maps to 404).
    /// </summary>
    [Fact]
    public async Task Split_ForeignOwned_Returns404()
    {
        var (api, _) = await CreateUserAsync();
        var foreignAccountId = await CreateAccountAsync(Guid.NewGuid(), "Foreign Acc");

        var split = await api.Accounts_GetAggregateSplitAsync(foreignAccountId, take: 36, ct: TestContext.Current.CancellationToken);

        split.Should().BeNull();
    }

    /// <summary>
    /// An account id that does not exist at all answers 404.
    /// </summary>
    [Fact]
    public async Task Split_MissingAccount_Returns404()
    {
        var (api, _) = await CreateUserAsync();

        var split = await api.Accounts_GetAggregateSplitAsync(Guid.NewGuid(), take: 36, ct: TestContext.Current.CancellationToken);

        split.Should().BeNull();
    }
}
