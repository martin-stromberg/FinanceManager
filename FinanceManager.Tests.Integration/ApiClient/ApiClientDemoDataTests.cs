using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Reports;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Statements;
using FinanceManager.Application.Demo;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Shared.Dtos.HomeKpi;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Reports;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for full demo-data generation via the public API endpoint.
/// </summary>
[Collection("DemoDataSerial")]
public class ApiClientDemoDataTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientDemoDataTests"/> class.
    /// </summary>
    /// <param name="factory">Shared application factory for integration testing.</param>
    public ApiClientDemoDataTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private FinanceManager.Shared.ApiClient CreateClient()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private async Task<(FinanceManager.Shared.ApiClient Api, Guid UserId)> CreateAuthenticatedUserAsync()
    {
        var api = CreateClient();
        var username = $"demouser_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new FinanceManager.Shared.Dtos.Users.RegisterRequest(username, "Secret123", null, null), CancellationToken.None);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userId = await db.Users
            .Where(x => x.UserName == username)
            .Select(x => x.Id)
            .FirstAsync(CancellationToken.None);

        return (api, userId);
    }

    private async Task CreateDemoDataForUserAsync(Guid userId)
    {
        using var scope = _factory.Services.CreateScope();
        var demoDataService = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
        await demoDataService.CreateDemoDataAsync(userId, true, CancellationToken.None);
    }

    /// <summary>
    /// Verifies that the public demo-data endpoint returns a successful response for an authenticated user.
    /// </summary>
    [Fact]
    public async Task Users_CreateDemoData_ShouldReturnAccepted_WhenCalledThroughApi()
    {
        var (api, userId) = await CreateAuthenticatedUserAsync();

        await api.Users_CreateDemoDataAsync(userId, false, CancellationToken.None);
    }

    /// <summary>
    /// Verifies that the endpoint creates the required contacts, savings plans, budgets,
    /// securities, imported price histories and security buy postings.
    /// </summary>
    [Fact]
    public async Task CreateDemoDataAsync_ShouldCreateCompleteSeedSet_WhenCreatePostingsTrue()
    {
        var (_, userId) = await CreateAuthenticatedUserAsync();
        await CreateDemoDataForUserAsync(userId);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var contacts = await db.Contacts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => x.Name)
            .ToListAsync(CancellationToken.None);
        var expectedContactNames = new[]
        {
            "Mama",
            "Telkommi",
            "Arbeitgeber GmbH",
            "Zentrial Versicherung",
            "SDAC",
            "Sabbel Lüchtenhausen",
            "Adli",
            "Didl",
            "Adeka",
            "Bäckerei Kramphove",
            "Bäckerei Feiping",
            "Bäckerei Schlonz"
        };
        Assert.All(expectedContactNames, item => Assert.Contains(item, contacts));

        var savingsPlans = await db.SavingsPlans
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => new { x.Name, x.TargetAmount, x.ContractNumber })
            .ToListAsync(CancellationToken.None);
        Assert.Contains(savingsPlans, x => x.Name == "SDAC Gebühr" && x.TargetAmount == 99.00m && !string.IsNullOrWhiteSpace(x.ContractNumber));
        Assert.Contains(savingsPlans, x => x.Name == "Hausratversicherung" && x.TargetAmount == 62.60m && !string.IsNullOrWhiteSpace(x.ContractNumber));
        Assert.Contains(savingsPlans, x => x.Name == "Auto" && x.TargetAmount == 14000.00m);
        Assert.Contains(savingsPlans, x => x.Name == "Urlaub" && x.TargetAmount == null);

        var budgetPurposes = await db.BudgetPurposes
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => new { x.Name, x.ValuationType })
            .ToListAsync(CancellationToken.None);
        Assert.Contains(budgetPurposes, x => x.Name == "Gehalt");
        Assert.Contains(budgetPurposes, x => x.Name == "Rückstellung Hausratversicherung");
        Assert.Contains(budgetPurposes, x => x.Name == "Hausratversicherung");
        Assert.Contains(budgetPurposes, x => x.Name == "Rückstellung SDAC");
        Assert.Contains(budgetPurposes, x => x.Name == "SDAC");
        Assert.Contains(budgetPurposes, x => x.Name == "Wohnungsmiete");
        Assert.Contains(budgetPurposes, x => x.Name == "Supermärkte & Einzelhandel" && x.ValuationType == BudgetValuationType.TotalBudget);
        Assert.Contains(budgetPurposes, x => x.Name == "Bäckereien & Cafés" && x.ValuationType == BudgetValuationType.TotalBudget);

        var securities = await db.Securities
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => new { x.Id, x.Name, x.Identifier, x.CurrencyCode, x.AlphaVantageCode, x.Region, x.Sector, x.Description })
            .ToListAsync(CancellationToken.None);
        Assert.Contains(securities, x => x.Name == "USHSIV-MSCI WLD"
                                         && x.Identifier == "LU00ABACAD96"
                                         && x.CurrencyCode == "EUR"
                                         && string.IsNullOrEmpty(x.AlphaVantageCode)
                                         && x.Region == "Global"
                                         && x.Sector == "MSCI World"
                                         && x.Description == "UShares MSCI World ETF");
        Assert.Contains(securities, x => x.Name == "Inländische Post AG"
                                         && x.Identifier == "DE0001112026"
                                         && x.CurrencyCode == "EUR"
                                         && x.Region == "DE"
                                         && x.Sector == "Logistik");

        var worldSecurityId = securities.Single(x => x.Name == "USHSIV-MSCI WLD").Id;
        var postSecurityId = securities.Single(x => x.Name == "Inländische Post AG").Id;
        var referenceMonthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var firstPriceDate = referenceMonthStart.AddYears(-2);
        var expectedBusinessDays = CountBusinessDays(firstPriceDate, referenceMonthStart);

        var worldPrices = await db.SecurityPrices
            .AsNoTracking()
            .Where(x => x.SecurityId == worldSecurityId)
            .OrderBy(x => x.Date)
            .ToListAsync(CancellationToken.None);
        var postPrices = await db.SecurityPrices
            .AsNoTracking()
            .Where(x => x.SecurityId == postSecurityId)
            .OrderBy(x => x.Date)
            .ToListAsync(CancellationToken.None);

        Assert.Equal(expectedBusinessDays, (worldPrices).Count());
        Assert.Equal(expectedBusinessDays, (postPrices).Count());
        Assert.Equal(11.36m, worldPrices.First().Close);
        Assert.Equal(44.25m, postPrices.First().Close);

        var homeKpis = await db.HomeKpis
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .OrderBy(x => x.SortOrder)
            .Select(x => new { x.Kind, x.PredefinedType, x.DisplayMode, x.SortOrder })
            .ToListAsync(CancellationToken.None);
        Assert.Equal(6, (homeKpis).Count());
        Assert.Equal(new[] { new { Kind = HomeKpiKind.Predefined, PredefinedType = (HomeKpiPredefined?)HomeKpiPredefined.AccountsAggregates, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 0 }, new { Kind = HomeKpiKind.Predefined, PredefinedType = (HomeKpiPredefined?)HomeKpiPredefined.SavingsPlanAggregates, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 1 }, new { Kind = HomeKpiKind.Predefined, PredefinedType = (HomeKpiPredefined?)HomeKpiPredefined.SecuritiesDividends, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 2 }, new { Kind = HomeKpiKind.Predefined, PredefinedType = (HomeKpiPredefined?)HomeKpiPredefined.MonthlyBudget, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 3 }, new { Kind = HomeKpiKind.Predefined, PredefinedType = (HomeKpiPredefined?)HomeKpiPredefined.OpenStatementDraftsCount, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 4 }, new { Kind = HomeKpiKind.ReportFavorite, PredefinedType = (HomeKpiPredefined?)null, DisplayMode = HomeKpiDisplayMode.TotalOnly, SortOrder = 5 } }, homeKpis);

        var reportFavorites = await db.ReportFavorites
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Name,
                x.PostingKind,
                x.Interval,
                x.IncludeCategory,
                x.ComparePrevious,
                x.CompareYear,
                x.CompareProjection
            })
            .ToListAsync(CancellationToken.None);
        Assert.Single(reportFavorites, x =>
            x.Name == "Contacts Monthly Analysis"
            && x.PostingKind == PostingKind.Contact
            && x.Interval == ReportInterval.Month
            && x.IncludeCategory
            && x.ComparePrevious
            && x.CompareYear
            && !x.CompareProjection);
        Assert.Single(reportFavorites, x =>
            x.Name == "Securities Projection"
            && x.PostingKind == PostingKind.Security
            && x.Interval == ReportInterval.Month
            && !x.IncludeCategory
            && !x.ComparePrevious
            && !x.CompareYear
            && x.CompareProjection);
        Assert.Single(reportFavorites, x =>
            x.Name == "Zinsen (Jährlich)"
            && x.PostingKind == PostingKind.Bank
            && x.Interval == ReportInterval.Year
            && !x.IncludeCategory
            && !x.ComparePrevious
            && x.CompareYear
            && x.CompareProjection);

        // The interest KPI tile must point at the interest report favorite so the home
        // dashboard shows the current year's interest total.
        var interestFavoriteId = await db.ReportFavorites
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId && x.Name == "Zinsen (Jährlich)")
            .Select(x => x.Id)
            .SingleAsync(CancellationToken.None);
        var interestKpi = await db.HomeKpis
            .AsNoTracking()
            .SingleAsync(x => x.OwnerUserId == userId && x.Kind == HomeKpiKind.ReportFavorite, CancellationToken.None);
        Assert.Equal(interestFavoriteId, interestKpi.ReportFavoriteId);

        // The yearly interest report relies on quarterly "Zinsgutschrift" postings and the
        // December year-end interest; both must exist in the seeded history.
        var ownAccountIds = await db.Accounts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);
        var bankSubjects = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId.HasValue && ownAccountIds.Contains(x.AccountId.Value))
            .Select(x => x.Subject)
            .ToListAsync(CancellationToken.None);
        Assert.Contains(bankSubjects, x => x != null && x.Contains("Zinsgutschrift", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(bankSubjects, x => x != null && x.Contains("Jahresendzinsen", StringComparison.OrdinalIgnoreCase));

        var buys = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Security && x.SecuritySubType == SecurityPostingSubType.Buy)
            .Where(x => x.SecurityId == worldSecurityId || x.SecurityId == postSecurityId)
            .ToListAsync(CancellationToken.None);
        Assert.Single(buys, x => x.SecurityId == worldSecurityId);
        Assert.Single(buys, x => x.SecurityId == postSecurityId);

        var firstMonth = referenceMonthStart.AddMonths(-23);
        var expectedWorldBuyMonthStart = firstMonth.AddMonths(2);
        var worldBuy = buys.Single(x => x.SecurityId == worldSecurityId);
        Assert.Equal(expectedWorldBuyMonthStart.Year, worldBuy.BookingDate.Year);
        Assert.Equal(expectedWorldBuyMonthStart.Month, worldBuy.BookingDate.Month);

        var worldDividends = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Security && x.SecuritySubType == SecurityPostingSubType.Dividend)
            .Where(x => x.SecurityId == worldSecurityId)
            .OrderBy(x => x.BookingDate)
            .ToListAsync(CancellationToken.None);
        Assert.NotEmpty(worldDividends);
        Assert.True(worldDividends.All(x => x.BookingDate >= expectedWorldBuyMonthStart));

        var userAccountIds = await db.Accounts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);
        var startgeld = await db.Postings
            .AsNoTracking()
            .Where(x => x.Subject == "Startgeld" && x.Amount == 5000.00m)
            .Where(x => x.AccountId.HasValue && userAccountIds.Contains(x.AccountId.Value))
            .ToListAsync(CancellationToken.None);
        Assert.Single(startgeld);
        Assert.Equal(firstMonth.Year, startgeld[0].BookingDate.Year);
        Assert.Equal(firstMonth.Month, startgeld[0].BookingDate.Month);

        var telkommiPostings = await db.Postings
            .AsNoTracking()
            .Where(x => x.Subject == "Mobilfunkvertrag Telkommi" && x.Amount == -49.90m)
            .Where(x => x.AccountId.HasValue && userAccountIds.Contains(x.AccountId.Value))
            .ToListAsync(CancellationToken.None);
        Assert.Equal(23, (telkommiPostings).Count());

        var autoReserveDebits = await db.Postings
            .AsNoTracking()
            .Where(x => x.Subject == "Rückstellung Auto" && x.Amount == -70.00m)
            .Where(x => x.AccountId.HasValue && userAccountIds.Contains(x.AccountId.Value))
            .ToListAsync(CancellationToken.None);
        Assert.Equal(23, (autoReserveDebits).Count());

        var autoReserveCredits = await db.Postings
            .AsNoTracking()
            .Where(x => x.Subject == "Rückstellung Auto" && x.Amount == 70.00m)
            .Where(x => x.AccountId.HasValue && userAccountIds.Contains(x.AccountId.Value))
            .ToListAsync(CancellationToken.None);
        Assert.Equal(23, (autoReserveCredits).Count());
    }

    /// <summary>
    /// Verifies that drafts for the current month remain unbooked and therefore do not create
    /// postings in the current month.
    /// </summary>
    [Fact]
    public async Task CreateDemoDataAsync_ShouldSkipCurrentMonthPostings()
    {
        var (_, userId) = await CreateAuthenticatedUserAsync();
        await CreateDemoDataForUserAsync(userId);

        var now = DateTime.UtcNow;
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var postingsCurrentMonth = await db.Postings
            .AsNoTracking()
            .Where(x => x.AccountId != null)
            .Where(x => x.BookingDate.Year == now.Year && x.BookingDate.Month == now.Month)
            .CountAsync(CancellationToken.None);
        Assert.Equal(0, postingsCurrentMonth);

        var currentMonthDrafts = await db.StatementDrafts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId && x.Status == StatementDraftStatus.Draft)
            .ToListAsync(CancellationToken.None);
        Assert.Equal(4, (currentMonthDrafts).Count());
    }

    /// <summary>
    /// Verifies reproducibility by comparing a deterministic sample of generated card postings
    /// across two independently seeded users.
    /// </summary>
    [Fact]
    public async Task CreateDemoDataAsync_ShouldUseDeterministicSeed()
    {
        var (_, userIdA) = await CreateAuthenticatedUserAsync();
        await CreateDemoDataForUserAsync(userIdA);
        var (_, userIdB) = await CreateAuthenticatedUserAsync();
        await CreateDemoDataForUserAsync(userIdB);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var accountIdsA = await db.Accounts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userIdA)
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);
        var accountIdsB = await db.Accounts
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userIdB)
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);

        var sampleA = await db.Postings
            .AsNoTracking()
            .Where(x => x.AccountId != null)
            .Where(x => x.Subject != null && x.Subject.StartsWith("Kartenzahlung"))
            .Where(x => accountIdsA.Contains(x.AccountId!.Value))
            .OrderBy(x => x.BookingDate)
            .ThenBy(x => x.Subject)
            .Select(x => new { x.BookingDate, x.Subject, x.Amount })
            .Take(40)
            .ToListAsync(CancellationToken.None);

        var sampleB = await db.Postings
            .AsNoTracking()
            .Where(x => x.AccountId != null)
            .Where(x => x.Subject != null && x.Subject.StartsWith("Kartenzahlung"))
            .Where(x => accountIdsB.Contains(x.AccountId!.Value))
            .OrderBy(x => x.BookingDate)
            .ThenBy(x => x.Subject)
            .Select(x => new { x.BookingDate, x.Subject, x.Amount })
            .Take(40)
            .ToListAsync(CancellationToken.None);

        Assert.Equal(40, (sampleA).Count());
        Assert.Equal(40, (sampleB).Count());
        Assert.Equivalent(sampleB, sampleA, strict: true);
    }

    /// <summary>
    /// Verifies the Bauspar demo scenario: dedicated savings account and savings plan linked
    /// together, monthly transfers from the giro account with counter-postings, year-end
    /// interest on both balances, a monthly budget and the report favorite using linked
    /// account postings as its source.
    /// </summary>
    [Fact]
    public async Task CreateDemoDataAsync_ShouldCreateBausparSet_WhenCreatePostingsTrue()
    {
        var (_, userId) = await CreateAuthenticatedUserAsync();
        await CreateDemoDataForUserAsync(userId);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var bausparAccount = await db.Accounts
            .AsNoTracking()
            .SingleAsync(x => x.OwnerUserId == userId && x.Name == "Bausparkonto", CancellationToken.None);
        Assert.Equal(AccountType.Savings, bausparAccount.Type);

        var giroAccount = await db.Accounts
            .AsNoTracking()
            .SingleAsync(x => x.OwnerUserId == userId && x.Name == "Girokonto", CancellationToken.None);

        var bausparenPlan = await db.SavingsPlans
            .AsNoTracking()
            .SingleAsync(x => x.OwnerUserId == userId && x.Name == "Bausparen", CancellationToken.None);
        Assert.Equal(SavingsPlanType.Recurring, bausparenPlan.Type);
        Assert.Equal(SavingsPlanInterval.Monthly, bausparenPlan.Interval);
        Assert.Equal(40000.00m, bausparenPlan.TargetAmount);

        var link = await db.SavingsPlanAccountLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.SavingsPlanId == bausparenPlan.Id && x.AccountId == bausparAccount.Id, CancellationToken.None);
        Assert.NotNull(link);

        // monthly transfers: giro -> bauspar with informal plan posting on the giro side
        var bausparInflows = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == bausparAccount.Id && x.Subject == "Bauspareinlage")
            .ToListAsync(CancellationToken.None);
        var giroOutflows = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == giroAccount.Id && x.Subject == "Bauspareinlage")
            .ToListAsync(CancellationToken.None);
        Assert.NotEmpty(bausparInflows);
        Assert.All(bausparInflows, x => Assert.True(x.Amount == 200.00m));
        Assert.NotEmpty(giroOutflows);
        Assert.All(giroOutflows, x => Assert.True(x.Amount == -200.00m));

        var planPostings = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.SavingsPlan && x.SavingsPlanId == bausparenPlan.Id)
            .ToListAsync(CancellationToken.None);
        Assert.Equal(bausparInflows.Count, (planPostings).Count());
        Assert.All(planPostings, x => Assert.True(x.Amount == 200.00m));

        // year-end interest on both balances
        var giroInterest = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == giroAccount.Id && x.Subject == "Jahresendzinsen 1 %")
            .ToListAsync(CancellationToken.None);
        var bausparInterest = await db.Postings
            .AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == bausparAccount.Id && x.Subject == "Jahresendzinsen 1 %")
            .ToListAsync(CancellationToken.None);
        Assert.NotEmpty(giroInterest);
        Assert.All(giroInterest, x => Assert.True(x.Amount > 0m));
        Assert.NotEmpty(bausparInterest);
        Assert.All(bausparInterest, x => Assert.True(x.Amount > 0m));

        // both balances are consistent: sum of own postings equals the stored balance
        var giroSum = await db.Postings.AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == giroAccount.Id && x.BookingDate <= DateTime.Today)
            .SumAsync(x => x.Amount, CancellationToken.None);
        var bausparSum = await db.Postings.AsNoTracking()
            .Where(x => x.Kind == PostingKind.Bank && x.AccountId == bausparAccount.Id && x.BookingDate <= DateTime.Today)
            .SumAsync(x => x.Amount, CancellationToken.None);
        Assert.Equal(giroSum, giroAccount.CurrentBalance);
        Assert.Equal(bausparSum, bausparAccount.CurrentBalance);

        var bausparBudget = await db.BudgetPurposes
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.OwnerUserId == userId && x.Name == "Bausparen" && x.SourceType == BudgetSourceType.SavingsPlan, CancellationToken.None);
        Assert.NotNull(bausparBudget);

        var favorite = await db.ReportFavorites
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.OwnerUserId == userId && x.Name == "Sparplanbwegungen (Monatlich)", CancellationToken.None);
        Assert.NotNull(favorite);
        Assert.Equal(PostingKind.SavingsPlan, favorite!.PostingKind);
        Assert.Equal(ReportInterval.Month, favorite.Interval);
        Assert.True(favorite.ComparePrevious);
        Assert.True(favorite.CompareYear);
        Assert.Equal(SavingsPlanPostingSource.LinkedAccountPostings, favorite.SavingsPlanPostingSource);
    }

    private static int CountBusinessDays(DateTime start, DateTime end)
    {
        var count = 0;
        for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            count++;
        }

        return count;
    }
}
