using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Shared.Dtos.Postings;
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

    /// <summary>Returns the id of the owner's Self contact, creating it when absent.</summary>
    /// <param name="ownerId">The user that owns the contact.</param>
    /// <returns>The id of the Self contact.</returns>
    private async Task<Guid> GetOrCreateSelfContactAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var existing = await db.Contacts
            .Where(c => c.OwnerUserId == ownerId && c.Type == ContactType.Self)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(TestContext.Current.CancellationToken);
        if (existing.HasValue) { return existing.Value; }
        var self = new Contact(ownerId, "Self", ContactType.Self, null);
        db.Contacts.Add(self);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return self.Id;
    }

    /// <summary>Seeds a person contact for the owner and returns its id.</summary>
    /// <param name="ownerId">The user that owns the contact.</param>
    /// <param name="name">The contact name.</param>
    /// <returns>The id of the created contact.</returns>
    private async Task<Guid> CreateContactAsync(Guid ownerId, string name)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var contact = new Contact(ownerId, name, ContactType.Person, null);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return contact.Id;
    }

    /// <summary>Seeds a bank posting for the account.</summary>
    /// <param name="ownerId">The user that owns the account.</param>
    /// <param name="accountId">The account the posting belongs to.</param>
    /// <param name="bookingDate">The booking date of the posting.</param>
    /// <param name="amount">The posting amount (positive = income, negative = expense).</param>
    /// <param name="contactId">Optional contact the posting is attributed to.</param>
    /// <param name="groupId">Optional group identifier marking the posting as part of a transfer pair.</param>
    private async Task AddPostingAsync(Guid ownerId, Guid accountId, DateTime bookingDate, decimal amount, Guid? contactId = null, Guid? groupId = null)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, contactId, null, null, bookingDate, amount);
        if (groupId.HasValue)
        {
            posting.SetGroup(groupId.Value);
        }
        db.Postings.Add(posting);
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

        Assert.NotNull(split);
        Assert.NotEmpty(split!.Points);
        var periodStartsInOrder = split.Points.Select(p => p.PeriodStart).ToArray();
        Assert.Equal(periodStartsInOrder.OrderBy(x => x).ToArray(), periodStartsInOrder);
        Assert.All(split.Points, p => Assert.True(p.Income >= 0m && p.Expense <= 0m));

        Assert.Equal(100m, split.CurrentMonthIncome);
        Assert.Equal(-40m, split.CurrentMonthExpense);
        Assert.Equal(200m, split.PreviousMonthIncome);
        Assert.Equal(-50m, split.PreviousMonthExpense);
        Assert.Equal(now.Year, split.Year);
        var ytdIncome = now.Month == 1 ? 100m : 300m;
        var ytdExpense = now.Month == 1 ? -40m : -90m;
        Assert.Equal(ytdIncome, split.YearToDateIncome);
        Assert.Equal(ytdExpense, split.YearToDateExpense);
    }

    /// <summary>
    /// Grouped postings attributed to the Self contact (value-neutral internal transfers) must be
    /// exposed as neutral sums per point while staying inside the regular income/expense sums; the
    /// month summaries keep counting them unchanged.
    /// </summary>
    [Fact]
    public async Task Split_ReportsNeutralPostingsPerPoint()
    {
        var (api, ownerId) = await CreateUserAsync();
        var accountId = await CreateAccountAsync(ownerId, "Neutral Acc");
        var selfContactId = await GetOrCreateSelfContactAsync(ownerId);

        var now = DateTime.UtcNow;
        var groupId = Guid.NewGuid();
        await AddPostingAsync(ownerId, accountId, now, 100m);
        await AddPostingAsync(ownerId, accountId, now, -40m);
        await AddPostingAsync(ownerId, accountId, now, 70m, selfContactId, groupId);
        await AddPostingAsync(ownerId, accountId, now, -30m, selfContactId, groupId);
        // A grouped posting attributed to a different contact is not neutral.
        var otherContactId = await CreateContactAsync(ownerId, "Other Person");
        await AddPostingAsync(ownerId, accountId, now, 20m, otherContactId, groupId);

        var split = await api.Accounts_GetAggregateSplitAsync(accountId, take: 36, ct: TestContext.Current.CancellationToken);

        Assert.NotNull(split);
        var point = split!.Points.Single(p => p.PeriodStart.Year == now.Year && p.PeriodStart.Month == now.Month);
        Assert.Equal(190m, point.Income);
        Assert.Equal(-70m, point.Expense);
        Assert.Equal(70m, point.NeutralIncome);
        Assert.Equal(-30m, point.NeutralExpense);
        Assert.Equal(190m, split.CurrentMonthIncome);
        Assert.Equal(-70m, split.CurrentMonthExpense);
    }

    /// <summary>
    /// The split endpoint requires authentication: an anonymous request answers 401.
    /// </summary>
    [Fact]
    public async Task Split_Unauthenticated_Returns401()
    {
        using var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await http.GetAsync($"/api/accounts/{Guid.NewGuid()}/aggregates/split", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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

        Assert.Null(split);
    }

    /// <summary>
    /// An account id that does not exist at all answers 404.
    /// </summary>
    [Fact]
    public async Task Split_MissingAccount_Returns404()
    {
        var (api, _) = await CreateUserAsync();

        var split = await api.Accounts_GetAggregateSplitAsync(Guid.NewGuid(), take: 36, ct: TestContext.Current.CancellationToken);

        Assert.Null(split);
    }
}
