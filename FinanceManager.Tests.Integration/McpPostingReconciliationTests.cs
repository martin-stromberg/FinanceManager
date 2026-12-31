using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Wire-level acceptance of the reconciliation MCP contract (issue #739) over true
/// <c>tools/call</c> JSON-RPC round-trips: the server-side period aggregation
/// <c>fm_postings_aggregate</c>, the balance history <c>fm_account_balance_history</c> and the
/// completeness metadata of <c>fm_postings_query</c> — including reversal-pair semantics across
/// period boundaries, empty periods, cent precision, preliminary amounts, booking/valuta
/// distinction, future-posting exclusion, record-level filter depth and the scope rules.
/// </summary>
public sealed class McpPostingReconciliationTests : McpIntegrationTestBase
{
    /// <summary>Initializes the suite with MCP enabled.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpPostingReconciliationTests(TestWebApplicationFactory factory) : base(factory)
    {
    }

    private async Task<(string Username, Guid AccountId)> RegisterAndSeedAccountAsync(
        FinanceManager.Shared.ApiClient api, string prefix, Action<SeedingContext>? seed = null)
    {
        var username = $"{prefix}_{Guid.NewGuid():N}"[..30];
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.UserName == username, TestContext.Current.CancellationToken);
        var bankContact = new Contact(user.Id, "Test Bank", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(user.Id, AccountType.Giro, "Reconciliation Account", null, bankContact.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        if (seed is not null)
        {
            seed(new SeedingContext(db, user.Id, account.Id));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        return (username, account.Id);
    }

    /// <summary>Seeding helper bundling the context, the owner id and the account id.</summary>
    /// <param name="Db">The application database context.</param>
    /// <param name="UserId">Owner user id.</param>
    /// <param name="AccountId">Account id.</param>
    /// <returns>The result.</returns>
    public sealed record SeedingContext(AppDbContext Db, Guid UserId, Guid AccountId)
    {
        /// <summary>Adds a bank posting on the account.</summary>
        /// <param name="bookingDate">Booking date.</param>
        /// <param name="amount">Signed amount.</param>
        /// <param name="valutaDate">Optional diverging valuta date.</param>
        /// <param name="preliminary">Whether the posting is preliminary.</param>
        /// <returns>The created posting.</returns>
        public Posting AddBankPosting(DateTime bookingDate, decimal amount, DateTime? valutaDate = null, bool preliminary = false)
        {
            var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, AccountId, null, null, null,
                bookingDate, amount, null, null, null, null);
            if (valutaDate.HasValue)
            {
                posting.SetValutaDate(valutaDate.Value);
            }
            if (preliminary)
            {
                posting.SetIsPreliminary(true);
            }
            Db.Postings.Add(posting);
            return posting;
        }
    }

    private static HttpClient CreateMcpClient(TestWebApplicationFactory factory, string pat)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);
        return client;
    }

    private async Task<string> CreateScopedAccessTokenAsync(HttpClient client, string username, params McpAccessScopeDto[] scopes)
    {
        var jwt = TestJwtTokens.Create(_factory.Services, JwtKey, username: username);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/mcp-accesses")
        {
            Content = JsonContent.Create(new McpAccessCreateRequest(
                Name: $"it-{Guid.NewGuid():N}"[..20],
                Description: null,
                Level: 4, // Individuell — the scope tuples are persisted as configured
                ApprovalMode: 0,
                ExpiresUtc: null,
                AllowedIpRanges: null,
                Scopes: scopes))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<McpAccessCreatedDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        return created!.PlainTextToken;
    }

    private static JsonElement Structured(JsonElement callResult) => callResult.GetProperty("structuredContent");

    private static object AggregateArgs(Guid accountId, string from, string to, string? interval = null, string? reversalMode = null, string? dateKind = null)
    {
        var args = new Dictionary<string, object?>
        {
            ["accountId"] = accountId.ToString(),
            ["from"] = from,
            ["to"] = to
        };
        if (interval is not null) { args["interval"] = interval; }
        if (reversalMode is not null) { args["reversalMode"] = reversalMode; }
        if (dateKind is not null) { args["dateKind"] = dateKind; }
        return args;
    }

    /// <summary>
    /// Core reconciliation acceptance: a complete reversal pair spanning two months is fully
    /// eliminated in the default mode (both sides, across the period boundary), every calendar
    /// month of the range is emitted including the empty ones with count=0/sumAmount=0, amounts
    /// close cent-exact and preliminary postings are included but separately exposed.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldEmitExactPeriods_WhenReversalPairCrossesPeriods()
    {
        var api = CreateApiClient();
        Posting? preliminary = null;
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000.55m);
            var original = seed.AddBankPosting(new DateTime(2025, 1, 20), 250m);
            var reversal = seed.AddBankPosting(new DateTime(2025, 2, 5), -250m);
            original.SetReversedBy(reversal, seed.UserId);
            reversal.SetReversalFor(original);
            seed.AddBankPosting(new DateTime(2025, 2, 14), -99.95m);
            preliminary = seed.AddBankPosting(new DateTime(2025, 3, 3), 12.34m, preliminary: true);
            // March otherwise empty; April fully empty inside the queried range
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-04-30"), id: 1));

        Assert.False(result.GetProperty("incompleteReversalsDetected").GetBoolean());
        Assert.Equal("month", result.GetProperty("interval").GetString());
        Assert.Equal("booking", result.GetProperty("dateKind").GetString());
        Assert.Equal("excludeReversalPairs", result.GetProperty("reversalMode").GetString());

        var periods = result.GetProperty("periods");
        Assert.Equal(4, periods.GetArrayLength());

        var jan = periods[0];
        Assert.Equal("2025-01-01", jan.GetProperty("periodStart").GetString());
        Assert.Equal(1, jan.GetProperty("count").GetInt32());
        Assert.Equal(1000.55m, jan.GetProperty("sumAmount").GetDecimal());

        var feb = periods[1];
        // the reversal half of the pair is eliminated as well — only the regular -99.95 remains
        Assert.Equal(1, feb.GetProperty("count").GetInt32());
        Assert.Equal(-99.95m, feb.GetProperty("sumAmount").GetDecimal());

        var mar = periods[2];
        Assert.Equal(1, mar.GetProperty("count").GetInt32());
        Assert.Equal(12.34m, mar.GetProperty("sumAmount").GetDecimal());
        Assert.Equal(1, mar.GetProperty("preliminaryCount").GetInt32());
        Assert.Equal(12.34m, mar.GetProperty("preliminarySum").GetDecimal());
        Assert.Equal(0, jan.GetProperty("preliminaryCount").GetInt32());

        var apr = periods[3];
        Assert.Equal(0, apr.GetProperty("count").GetInt32());
        Assert.Equal(0m, apr.GetProperty("sumAmount").GetDecimal());
    }

    /// <summary>
    /// <c>includeAll</c> keeps both sides of a complete reversal pair; <c>netted</c> delivers the
    /// identical raw values because reversal postings already carry the negated amount.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldKeepPairSides_WhenIncludeAllOrNetted()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg_incl", seed =>
        {
            var original = seed.AddBankPosting(new DateTime(2025, 1, 20), 250m);
            var reversal = seed.AddBankPosting(new DateTime(2025, 1, 21), -250m);
            original.SetReversedBy(reversal, seed.UserId);
            reversal.SetReversalFor(original);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        foreach (var mode in new[] { "includeAll", "netted" })
        {
            var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
                AggregateArgs(accountId, "2025-01-01", "2025-01-31", reversalMode: mode), id: 2));
            var jan = result.GetProperty("periods")[0];
            Assert.Equal(2, jan.GetProperty("count").GetInt32());
            Assert.Equal(0m, jan.GetProperty("sumAmount").GetDecimal());
            Assert.Equal(mode, result.GetProperty("reversalMode").GetString());
        }

        // and the default eliminates the same-period pair entirely
        var excluded = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 3));
        Assert.Equal(0, excluded.GetProperty("periods")[0].GetProperty("count").GetInt32());
    }

    /// <summary>
    /// One-sided or dangling reversal linkages are never guessed: the postings stay effective
    /// and the response raises <c>incompleteReversalsDetected</c> — in every reversal mode.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldWarnAndKeepEffective_WhenLinkageIncomplete()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg_inc", seed =>
        {
            var original = seed.AddBankPosting(new DateTime(2025, 1, 20), 250m);
            var oneSided = seed.AddBankPosting(new DateTime(2025, 1, 21), -250m);
            // only one direction linked — the original never confirms the reversal
            oneSided.SetReversalFor(original);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 1));
        Assert.True(result.GetProperty("incompleteReversalsDetected").GetBoolean());
        var jan = result.GetProperty("periods")[0];
        // nothing eliminated: both postings stay effective
        Assert.Equal(2, jan.GetProperty("count").GetInt32());
        Assert.Equal(0m, jan.GetProperty("sumAmount").GetDecimal());
    }

    /// <summary>
    /// A structurally complete pair with non-negated amounts (+100/-90) is contradictory data:
    /// the default mode still eliminates it as a pair, but the warning is raised; the raw modes
    /// keep both rows and raise the same warning.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldWarn_WhenCompletePairAmountsContradict()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg_anom", seed =>
        {
            var original = seed.AddBankPosting(new DateTime(2025, 1, 20), 100m);
            var reversal = seed.AddBankPosting(new DateTime(2025, 1, 21), -90m);
            original.SetReversedBy(reversal, seed.UserId);
            reversal.SetReversalFor(original);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        foreach (var mode in new[] { "excludeReversalPairs", "includeAll", "netted" })
        {
            var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
                AggregateArgs(accountId, "2025-01-01", "2025-01-31", reversalMode: mode), id: 10));
            Assert.True(result.GetProperty("incompleteReversalsDetected").GetBoolean());
            var jan = result.GetProperty("periods")[0];
            if (mode == "excludeReversalPairs")
            {
                Assert.Equal(0, jan.GetProperty("count").GetInt32());
                Assert.Equal(0m, jan.GetProperty("sumAmount").GetDecimal());
            }
            else
            {
                Assert.Equal(2, jan.GetProperty("count").GetInt32());
                Assert.Equal(10m, jan.GetProperty("sumAmount").GetDecimal());
            }
        }
    }

    /// <summary>
    /// The period assignment follows the chosen date kind: a posting booked on January 31 with
    /// valuta February 2 counts into January under <c>booking</c> (the default) and into
    /// February under <c>valuta</c>.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldAssignByDateKind_WhenValutaDiverges()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg_val", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 31), 42m, valutaDate: new DateTime(2025, 2, 2));
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var booking = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-02-28"), id: 1));
        Assert.Equal(1, booking.GetProperty("periods")[0].GetProperty("count").GetInt32());
        Assert.Equal(0, booking.GetProperty("periods")[1].GetProperty("count").GetInt32());

        var valuta = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-02-28", dateKind: "valuta"), id: 2));
        Assert.Equal(0, valuta.GetProperty("periods")[0].GetProperty("count").GetInt32());
        Assert.Equal(1, valuta.GetProperty("periods")[1].GetProperty("count").GetInt32());
        Assert.Equal(42m, valuta.GetProperty("periods")[1].GetProperty("sumAmount").GetDecimal());
    }

    /// <summary>
    /// Historical or backup-restored postings can carry the system-wide unset-valuta sentinel
    /// <see cref="DateTime.MinValue"/>. In the valuta view the aggregation applies the established
    /// reporting fallback and assigns them to their booking date instead of calendar year 1.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldUseBookingDate_WhenValutaIsMinValue()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_agg_minval", seed =>
        {
            seed.AddBankPosting(new DateTime(2026, 1, 10), 123m, valutaDate: DateTime.MinValue);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2026-01-01", "2026-01-31", dateKind: "valuta"), id: 1));

        var january = result.GetProperty("periods")[0];
        Assert.Equal(1, january.GetProperty("count").GetInt32());
        Assert.Equal(123m, january.GetProperty("sumAmount").GetDecimal());
    }

    /// <summary>
    /// The balance history uses the same sentinel fallback and therefore stays internally
    /// reconcilable: the posting appears as a movement on its booking date and that movement
    /// explains the end balance — no contribution may reach the balance while missing from every
    /// movement period.
    /// </summary>
    [Fact]
    public async Task FmAccountBalanceHistory_ShouldUseBookingDate_WhenValutaIsMinValue()
    {
        var api = CreateApiClient();
        var today = DateTime.UtcNow.Date;
        var bookingDate = today.AddDays(-5);
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_bal_minval", seed =>
        {
            seed.AddBankPosting(bookingDate, 123m, valutaDate: DateTime.MinValue);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(accountId, bookingDate.AddDays(-1).ToString("yyyy-MM-dd"), today.ToString("yyyy-MM-dd"), interval: "day", dateKind: "valuta"), id: 1));

        var bookingPeriod = result.GetProperty("periods").EnumerateArray()
            .Single(p => p.GetProperty("periodStart").GetString() == bookingDate.ToString("yyyy-MM-dd"));
        Assert.Equal(1, bookingPeriod.GetProperty("count").GetInt32());
        Assert.Equal(123m, bookingPeriod.GetProperty("sumAmount").GetDecimal());
        Assert.Equal(123m, bookingPeriod.GetProperty("endBalance").GetDecimal());
        Assert.False(result.GetProperty("futurePostingsExcluded").GetBoolean());
    }

    /// <summary>
    /// The balance history accumulates the pure posting sum since data begin cent-exact across
    /// the periods; months without movement carry the unchanged end balance.
    /// </summary>
    [Fact]
    public async Task FmAccountBalanceHistory_ShouldAccumulateEndBalance_WhenPeriodsEmpty()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_bal", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000.55m);
            seed.AddBankPosting(new DateTime(2025, 2, 14), -99.95m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(accountId, "2025-01-01", "2025-04-30"), id: 1));

        var periods = result.GetProperty("periods");
        Assert.Equal(4, periods.GetArrayLength());
        Assert.Equal(1000.55m, periods[0].GetProperty("endBalance").GetDecimal());
        Assert.Equal(900.60m, periods[1].GetProperty("endBalance").GetDecimal());
        // empty March and April carry the unchanged end balance with zeroed movement
        Assert.Equal(900.60m, periods[2].GetProperty("endBalance").GetDecimal());
        Assert.Equal(0, periods[2].GetProperty("count").GetInt32());
        Assert.Equal(900.60m, periods[3].GetProperty("endBalance").GetDecimal());
        Assert.False(result.GetProperty("futurePostingsExcluded").GetBoolean());
    }

    /// <summary>
    /// Postings dated after "today" never enter any end balance — they are exposed separately
    /// through the future-postings fields so the balance stays comparable with the bank.
    /// </summary>
    [Fact]
    public async Task FmAccountBalanceHistory_ShouldExcludeFuturePostings_WhenDatedAfterToday()
    {
        var api = CreateApiClient();
        var today = DateTime.UtcNow.Date;
        var future = today.AddDays(10);
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_bal_fut", seed =>
        {
            seed.AddBankPosting(today.AddDays(-5), 500m);
            seed.AddBankPosting(future, 777m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var from = today.AddDays(-30).ToString("yyyy-MM-dd");
        var to = future.AddDays(5).ToString("yyyy-MM-dd");
        var result = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(accountId, from, to, interval: "month"), id: 1));

        Assert.True(result.GetProperty("futurePostingsExcluded").GetBoolean());
        Assert.Equal(1, result.GetProperty("futurePostingsCount").GetInt32());
        Assert.Equal(777m, result.GetProperty("futurePostingsSum").GetDecimal());
        foreach (var period in result.GetProperty("periods").EnumerateArray())
        {
            // the future 777 never enter any end balance — the balance is the past 500 throughout
            Assert.Equal(500m, period.GetProperty("endBalance").GetDecimal());
        }
    }

    /// <summary>
    /// A future-dated reversal must not remove its already effective original from the current
    /// balance history: the original remains in movement and end balances while the reversal is
    /// separately visible in the future-posting fields.
    /// </summary>
    [Fact]
    public async Task FmAccountBalanceHistory_ShouldNotLetFutureReversalEliminatePastOriginal()
    {
        var api = CreateApiClient();
        var today = DateTime.UtcNow.Date;
        var originalDate = today.AddDays(-5);
        var reversalDate = today.AddDays(5);
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_bal_fre", seed =>
        {
            var original = seed.AddBankPosting(originalDate, 500m);
            var reversal = seed.AddBankPosting(reversalDate, -500m);
            original.SetReversedBy(reversal, seed.UserId);
            reversal.SetReversalFor(original);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(accountId, originalDate.AddDays(-1).ToString("yyyy-MM-dd"), reversalDate.AddDays(1).ToString("yyyy-MM-dd"), interval: "day"), id: 1));

        Assert.False(result.GetProperty("incompleteReversalsDetected").GetBoolean());
        Assert.True(result.GetProperty("futurePostingsExcluded").GetBoolean());
        Assert.Equal(1, result.GetProperty("futurePostingsCount").GetInt32());
        Assert.Equal(-500m, result.GetProperty("futurePostingsSum").GetDecimal());
        var periods = result.GetProperty("periods").EnumerateArray().ToArray();
        Assert.Equal(1, periods.Sum(p => p.GetProperty("count").GetInt32()));
        Assert.Equal(500m, periods.Sum(p => p.GetProperty("sumAmount").GetDecimal()));
        Assert.Equal(0m, periods[0].GetProperty("endBalance").GetDecimal());
        Assert.All(periods.Skip(1), period => Assert.Equal(500m, period.GetProperty("endBalance").GetDecimal()));
    }

    /// <summary>
    /// <c>fm_postings_query</c> reports <c>totalCount</c> and <c>hasMore</c> of the effective
    /// result set: paging up to the total is possible without a silent gap.
    /// </summary>
    [Fact]
    public async Task FmPostingsQuery_ShouldReportTotalCountAndHasMore_WhenResultPaged()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_page", seed =>
        {
            for (var i = 0; i < 5; i++)
            {
                seed.AddBankPosting(new DateTime(2025, 1, 10 + i), 10m + i);
            }
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var page1 = Structured(await CallToolAsync(mcpClient, "fm_postings_query",
            new { accountId = accountId.ToString(), skip = 0, take = 2 }, id: 1));
        Assert.Equal(5, page1.GetProperty("totalCount").GetInt32());
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        Assert.Equal(2, page1.GetProperty("postings").GetArrayLength());

        var page3 = Structured(await CallToolAsync(mcpClient, "fm_postings_query",
            new { accountId = accountId.ToString(), skip = 4, take = 2 }, id: 2));
        Assert.Equal(5, page3.GetProperty("totalCount").GetInt32());
        Assert.False(page3.GetProperty("hasMore").GetBoolean());
        Assert.Single(page3.GetProperty("postings").EnumerateArray());
    }

    /// <summary>
    /// Record-level filters act through the uniform anchor judgment: when the account type is
    /// excluded by the scope rows of the access, the query response is the leak-free empty page
    /// with totalCount 0 — although postings exist — and the aggregation response carries the
    /// zeroed periods of the same shape without any existence signal.
    /// </summary>
    [Fact]
    public async Task ReconciliationTools_ShouldNotLeak_WhenRecordFilterExcludesAnchor()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_filter", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // scope row: postings readable, but only for savings accounts (type 1) — the giro account
        // (type 0) of the fixture is excluded by the record-level filter
        var pat = await CreateScopedAccessTokenAsync(client, username,
            new McpAccessScopeDto(Guid.Empty, 4, 0, "1", null, null, null, null),
            new McpAccessScopeDto(Guid.Empty, 0, 0, null, null, null, null, null));
        using var mcpClient = CreateMcpClient(_factory, pat);

        var query = Structured(await CallToolAsync(mcpClient, "fm_postings_query",
            new { accountId = accountId.ToString(), skip = 0, take = 10 }, id: 1));
        Assert.Equal(0, query.GetProperty("totalCount").GetInt32());
        Assert.False(query.GetProperty("hasMore").GetBoolean());
        Assert.Equal(0, query.GetProperty("postings").GetArrayLength());

        var aggregate = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-02-28"), id: 2));
        Assert.Equal(2, aggregate.GetProperty("periods").GetArrayLength());
        foreach (var period in aggregate.GetProperty("periods").EnumerateArray())
        {
            Assert.Equal(0, period.GetProperty("count").GetInt32());
            Assert.Equal(0m, period.GetProperty("sumAmount").GetDecimal());
        }

        // an unknown account id yields the identically shaped zeroed response — no existence signal
        var unknown = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(Guid.NewGuid(), "2025-01-01", "2025-02-28"), id: 3));
        Assert.Equal(
            JsonSerializer.Serialize(aggregate.GetProperty("periods")),
            JsonSerializer.Serialize(unknown.GetProperty("periods")));
    }

    /// <summary>
    /// The balance history must honor the record-level filter of its additional accounts read
    /// scope, not only the postings scope: when the accounts row admits only savings accounts,
    /// a giro account yields the same zeroed shape as an unknown account although the postings
    /// row itself is unfiltered. The postings-only aggregation intentionally remains readable.
    /// </summary>
    [Fact]
    public async Task FmAccountBalanceHistory_ShouldNotLeak_WhenAccountRecordFilterExcludesAccount()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_accfilter", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // postings read is unfiltered (data type 4); accounts read exists but admits only type 1.
        // The fixture account is type 0 (giro), so the account record itself is filtered out.
        var pat = await CreateScopedAccessTokenAsync(client, username,
            new McpAccessScopeDto(Guid.Empty, 4, 0, null, null, null, null, null),
            new McpAccessScopeDto(Guid.Empty, 0, 0, "1", null, null, null, null));
        using var mcpClient = CreateMcpClient(_factory, pat);

        // Documented contract boundary: fm_postings_aggregate needs only the postings scope and
        // therefore remains readable here — unlike the balance history, which also reads accounts.
        var aggregate = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 1));
        Assert.Equal(1000m, aggregate.GetProperty("periods")[0].GetProperty("sumAmount").GetDecimal());

        var history = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 2));
        Assert.False(history.GetProperty("incompleteReversalsDetected").GetBoolean());
        Assert.False(history.GetProperty("futurePostingsExcluded").GetBoolean());
        Assert.Equal(0, history.GetProperty("futurePostingsCount").GetInt32());
        Assert.Equal(0m, history.GetProperty("futurePostingsSum").GetDecimal());
        foreach (var period in history.GetProperty("periods").EnumerateArray())
        {
            Assert.Equal(0, period.GetProperty("count").GetInt32());
            Assert.Equal(0m, period.GetProperty("sumAmount").GetDecimal());
            Assert.Equal(0m, period.GetProperty("endBalance").GetDecimal());
        }

        // Unknown and filtered accounts are indistinguishable at the period payload level.
        var unknown = Structured(await CallToolAsync(mcpClient, "fm_account_balance_history",
            AggregateArgs(Guid.NewGuid(), "2025-01-01", "2025-01-31"), id: 3));
        Assert.Equal(
            JsonSerializer.Serialize(history.GetProperty("periods")),
            JsonSerializer.Serialize(unknown.GetProperty("periods")));
    }

    /// <summary>
    /// Record-level filters permit the matching anchor: a giro-only scope row admits the giro
    /// account and the aggregation exposes the real sums.
    /// </summary>
    [Fact]
    public async Task ReconciliationTools_ShouldAggregate_WhenRecordFilterAdmitsAnchor()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_admit", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateScopedAccessTokenAsync(client, username,
            new McpAccessScopeDto(Guid.Empty, 4, 0, "0", null, null, null, null),
            new McpAccessScopeDto(Guid.Empty, 0, 0, null, null, null, null, null));
        using var mcpClient = CreateMcpClient(_factory, pat);

        var aggregate = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 1));
        Assert.Equal(1, aggregate.GetProperty("periods")[0].GetProperty("count").GetInt32());
        Assert.Equal(1000m, aggregate.GetProperty("periods")[0].GetProperty("sumAmount").GetDecimal());
    }

    /// <summary>
    /// Scope rules of the contract: the posting aggregation succeeds with (Buchungen, Lesen)
    /// alone — (Reports, Lesen) is not part of the contract — while the balance history
    /// additionally requires (Konten, Lesen) and is denied without it.
    /// </summary>
    [Fact]
    public async Task ReconciliationTools_ShouldEnforceScopes_OfTheContract()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_scope", seed =>
        {
            seed.AddBankPosting(new DateTime(2025, 1, 10), 1000m);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // only (Postings, Read) — no accounts scope, no reports scope
        var pat = await CreateScopedAccessTokenAsync(client, username,
            new McpAccessScopeDto(Guid.Empty, 4, 0, null, null, null, null, null));
        using var mcpClient = CreateMcpClient(_factory, pat);

        // the aggregation works with (Buchungen, Lesen) alone and needs no report scope
        var aggregate = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 1));
        Assert.Equal(1000m, aggregate.GetProperty("periods")[0].GetProperty("sumAmount").GetDecimal());

        // the balance history is denied without (Konten, Lesen)
        var response = await mcpClient.PostAsJsonAsync("/mcp", new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/call",
            @params = new { name = "fm_account_balance_history", arguments = AggregateArgs(accountId, "2025-01-01", "2025-01-31") }
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        // scope denials are defined domain errors and surface as JSON-RPC errors carrying the stable code
        Assert.True(doc.TryGetProperty("error", out var errorElement));
        Assert.Contains("Err_Mcp_ScopeDenied", errorElement.GetRawText());

        // with both scopes the balance history succeeds
        var patFull = await CreateScopedAccessTokenAsync(client, username,
            new McpAccessScopeDto(Guid.Empty, 4, 0, null, null, null, null, null),
            new McpAccessScopeDto(Guid.Empty, 0, 0, null, null, null, null, null));
        using var mcpClientFull = CreateMcpClient(_factory, patFull);
        var history = Structured(await CallToolAsync(mcpClientFull, "fm_account_balance_history",
            AggregateArgs(accountId, "2025-01-01", "2025-01-31"), id: 3));
        Assert.Equal(1000m, history.GetProperty("periods")[0].GetProperty("endBalance").GetDecimal());
    }

    /// <summary>
    /// Argument validation: <c>to</c> before <c>from</c> and unknown enum values are rejected
    /// with the defined invalid-arguments error instead of a silent assumption.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldRejectInvalidArguments()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_args");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        foreach (var args in new object[]
        {
            AggregateArgs(accountId, "2025-02-01", "2025-01-01"),
            AggregateArgs(accountId, "2025-01-01", "2025-01-31", interval: "week"),
            AggregateArgs(accountId, "2025-01-01", "2025-01-31", reversalMode: "unknown")
        })
        {
            var response = await mcpClient.PostAsJsonAsync("/mcp", new
            {
                jsonrpc = "2.0",
                id = 9,
                method = "tools/call",
                @params = new { name = "fm_postings_aggregate", arguments = args }
            }, cancellationToken: TestContext.Current.CancellationToken);
            var doc = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(doc.GetProperty("result").GetProperty("isError").GetBoolean());
        }
    }
    /// <summary>
    /// Acceptance scenario 1 of the plan: the month reconciliation over a full year on an
    /// account with more than 200 bank postings — complete reversal pairs across period
    /// boundaries, preliminary and replaced preliminary postings, an incomplete linkage and
    /// empty periods — verified period by period against an independent hand calculation.
    /// The response carries exclusively aggregated period values, never posting objects or
    /// booking texts.
    /// </summary>
    [Fact]
    public async Task FmPostingsAggregate_ShouldMatchIndependentControlCalculation_WhenAccountHasOver200Postings()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_big", seed =>
        {
            // 20 regular postings in every month except March and August → 200 postings
            for (var month = 1; month <= 12; month++)
            {
                if (month is 3 or 8) { continue; }
                for (var i = 0; i < 20; i++)
                {
                    seed.AddBankPosting(new DateTime(2025, month, 1 + (i % 27)), (month * 10m) + 0.05m);
                }
            }
            // complete pair across a period boundary: eliminated on both sides in the default mode
            var crossOriginal = seed.AddBankPosting(new DateTime(2025, 1, 20), 250m);
            var crossReversal = seed.AddBankPosting(new DateTime(2025, 2, 5), -250m);
            crossOriginal.SetReversedBy(crossReversal, seed.UserId);
            crossReversal.SetReversalFor(crossOriginal);
            // complete pair inside May: eliminated
            var mayOriginal = seed.AddBankPosting(new DateTime(2025, 5, 10), 100m);
            var mayReversal = seed.AddBankPosting(new DateTime(2025, 5, 12), -100m);
            mayOriginal.SetReversedBy(mayReversal, seed.UserId);
            mayReversal.SetReversalFor(mayOriginal);
            // two preliminary postings in June: effective and separately disclosed
            seed.AddBankPosting(new DateTime(2025, 6, 3), 40.50m, preliminary: true);
            seed.AddBankPosting(new DateTime(2025, 6, 4), 60.25m, preliminary: true);
            // replaced preliminary in July: the pair is eliminated, the final booking stays
            var preliminary = seed.AddBankPosting(new DateTime(2025, 7, 5), 42.42m, preliminary: true);
            var replacementReversal = seed.AddBankPosting(new DateTime(2025, 7, 20), -42.42m);
            preliminary.SetReversedBy(replacementReversal, seed.UserId);
            replacementReversal.SetReversalFor(preliminary);
            seed.AddBankPosting(new DateTime(2025, 7, 20), 42.42m);
            // one-sided linkage in September: never guessed, both sides stay effective
            var sepOriginal = seed.AddBankPosting(new DateTime(2025, 9, 10), 10.10m);
            seed.AddBankPosting(new DateTime(2025, 9, 11), -10.10m).SetReversalFor(sepOriginal);
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        var result = Structured(await CallToolAsync(mcpClient, "fm_postings_aggregate",
            AggregateArgs(accountId, "2025-01-01", "2025-12-31"), id: 1));

        Assert.True(result.GetProperty("incompleteReversalsDetected").GetBoolean());
        var periods = result.GetProperty("periods").EnumerateArray().ToArray();
        Assert.Equal(12, periods.Length);

        // Independent hand calculation over the seeded raw postings (regulars contribute
        // 20 × (10m + 0.05) = 200m + 1.00 per occupied month; pairs eliminated as seeded):
        var expected = new (decimal Sum, int Count, int PreliminaryCount, decimal PreliminarySum)[]
        {
            (201.00m, 20, 0, 0m),       // Jan — cross-boundary original eliminated
            (401.00m, 20, 0, 0m),       // Feb — cross-boundary reversal eliminated
            (0m, 0, 0, 0m),             // Mar — empty calendar period
            (801.00m, 20, 0, 0m),       // Apr
            (1001.00m, 20, 0, 0m),      // May — in-month pair eliminated
            (1301.75m, 22, 2, 100.75m), // Jun — two preliminary postings included
            (1443.42m, 21, 0, 0m),      // Jul — replaced preliminary pair eliminated, final stays
            (0m, 0, 0, 0m),             // Aug — empty calendar period
            (1801.00m, 22, 0, 0m),      // Sep — one-sided pair stays effective, nets to zero
            (2001.00m, 20, 0, 0m),      // Oct
            (2201.00m, 20, 0, 0m),      // Nov
            (2401.00m, 20, 0, 0m)       // Dec
        };
        for (var i = 0; i < 12; i++)
        {
            var period = periods[i];
            Assert.Equal(new DateTime(2025, i + 1, 1).ToString("yyyy-MM-dd"), period.GetProperty("periodStart").GetString());
            Assert.Equal(expected[i].Sum, period.GetProperty("sumAmount").GetDecimal());
            Assert.Equal(expected[i].Count, period.GetProperty("count").GetInt32());
            Assert.Equal(expected[i].PreliminaryCount, period.GetProperty("preliminaryCount").GetInt32());
            Assert.Equal(expected[i].PreliminarySum, period.GetProperty("preliminarySum").GetDecimal());
            // aggregated shape only: exactly the five period keys, no posting-level data
            Assert.Equal(5, period.EnumerateObject().Count());
        }
        Assert.DoesNotContain("postingText", result.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Acceptance scenario 5 of the plan: paging completeness of <c>fm_postings_query</c> over
    /// a hit set beyond 200 postings combined with a date filter — leafing through pages until
    /// <c>hasMore</c> is false reproduces the full effective set without a silent gap or a
    /// duplicate, and <c>totalCount</c> matches the effective hit count.
    /// </summary>
    [Fact]
    public async Task FmPostingsQuery_ShouldPageCompleteSetWithoutGaps_WhenHitCountBeyond200()
    {
        var api = CreateApiClient();
        var (username, accountId) = await RegisterAndSeedAccountAsync(api, "mcp_bigpage", seed =>
        {
            // 230 postings inside the filter window
            for (var i = 0; i < 230; i++)
            {
                seed.AddBankPosting(new DateTime(2025, 1 + (i % 12), 1 + (i % 28)), 1m + (i * 0.01m));
            }
            // 20 postings outside the filter window — never part of the effective hit set
            for (var i = 0; i < 20; i++)
            {
                seed.AddBankPosting(new DateTime(2024, 1 + (i % 12), 1 + (i % 28)), -5m);
            }
        });

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = CreateMcpClient(_factory, pat);

        const int take = 25;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var skip = 0;
        var iterations = 0;
        while (true)
        {
            Assert.True(iterations < 20, "paging did not terminate");
            iterations++;
            var page = Structured(await CallToolAsync(mcpClient, "fm_postings_query",
                new { accountId = accountId.ToString(), from = "2025-01-01", to = "2025-12-31", skip, take }, id: iterations));
            Assert.Equal(230, page.GetProperty("totalCount").GetInt32());
            var postings = page.GetProperty("postings").EnumerateArray().ToArray();
            foreach (var posting in postings)
            {
                Assert.True(ids.Add(posting.GetProperty("id").GetString()!), "duplicate posting id across pages");
            }
            if (!page.GetProperty("hasMore").GetBoolean())
            {
                break;
            }
            Assert.NotEmpty(postings);
            skip += postings.Length;
        }

        Assert.Equal(230, ids.Count);
        Assert.Equal(10, iterations); // 9 full pages of 25 plus the final page of 5
    }
}
