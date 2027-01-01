using FinanceManager.Application.Securities;
using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Portfolio;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Portfolio;

/// <summary>
/// Integration tests for <see cref="PortfolioAnalysisReportService"/> covering portfolio structure
/// aggregation, grouping and user-scoping. Uses EF Core InMemory database with a fresh instance per test
/// and the real <see cref="FifoCostBasisCalculator"/> / <see cref="ReturnCalculationService"/> implementations.
/// </summary>
public sealed class PortfolioAnalysisReportServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly PortfolioAnalysisReportService _sut;

    /// <summary>
    /// Sets up a fresh in-memory <see cref="AppDbContext"/> and wires the service under test with
    /// real <see cref="FifoCostBasisCalculator"/> and <see cref="ReturnCalculationService"/>
    /// implementations, so tests exercise actual cost-basis and return math rather than mocked-out
    /// approximations.
    /// </summary>
    public PortfolioAnalysisReportServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);

        _sut = CreateSut(FinanceManager.Tests.TestHelpers.TestFxRateService.EurIdentity());
    }

    private PortfolioAnalysisReportService CreateSut(IFxRateService fxRates)
    {
        var fifo = new FifoCostBasisCalculator(NullLogger<FifoCostBasisCalculator>.Instance);
        var calc = new ReturnCalculationService(NullLogger<ReturnCalculationService>.Instance);
        var effectiveTransactions = new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance);
        return new PortfolioAnalysisReportService(_db, fifo, calc, effectiveTransactions, fxRates);
    }

    /// <summary>Releases the in-memory <see cref="AppDbContext"/> used by each test.</summary>
    public void Dispose() => _db.Dispose();

    private User CreateUser()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        return user;
    }

    private Security CreateSecurity(Guid ownerUserId, string name, Guid? categoryId = null, string? region = null, string? sector = null, string currencyCode = "EUR")
    {
        var security = new Security(ownerUserId, name, name.ToUpperInvariant(), null, null, currencyCode, categoryId, region, sector);
        _db.Securities.Add(security);
        return security;
    }

    private async Task<Account> CreateAccountAsync(Guid ownerUserId, decimal currentBalance, string name = "Depot Cash")
    {
        var bank = new Contact(ownerUserId, $"Bank-{Guid.NewGuid():N}", ContactType.Bank, null, null);
        _db.Contacts.Add(bank);
        await _db.SaveChangesAsync();

        var account = new Account(ownerUserId, AccountType.Giro, name, null, bank.Id);
        if (currentBalance != 0m)
        {
            account.AdjustBalance(currentBalance);
        }

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        return account;
    }

    private void AddBuyPosting(Guid securityId, DateTime date, decimal amount, decimal quantity, Guid? groupId = null)
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId, date, -Math.Abs(amount), null, null, null, SecurityPostingSubType.Buy, quantity);
        if (groupId.HasValue)
        {
            posting.SetGroup(groupId.Value);
        }

        _db.Postings.Add(posting);
    }

    private void AddSellPosting(Guid securityId, DateTime date, decimal amount, decimal quantity)
        => _db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId, date, Math.Abs(amount), null, null, null, SecurityPostingSubType.Sell, quantity));

    private void AddDividendPosting(Guid securityId, DateTime date, decimal amount)
        => _db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId, date, Math.Abs(amount), null, null, null, SecurityPostingSubType.Dividend, null));

    private void AddBankPosting(Guid accountId, Guid groupId, DateTime date, decimal amount = 0m)
        => _db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, amount).SetGroup(groupId));

    private void AddPrice(Guid securityId, DateTime date, decimal close)
        => _db.SecurityPrices.Add(new SecurityPrice(securityId, date, close));

    /// <summary>
    /// Verifies the baseline structure calculation for a single held security: market value,
    /// invested capital, and unrealized gain/loss are computed correctly from one buy and a current
    /// price, and the position shows up in the top-positions list.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_SingleSecurity_ReturnsCorrectStructure()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 120m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(1200m, report.Structure.TotalMarketValue);
        Assert.Equal(1000m, report.Structure.InvestedCapital);
        Assert.Equal(200m, report.Structure.UnrealizedGainLoss);
        Assert.Single(report.Structure.TopPositions, p => p.SecurityId == security.Id && p.MarketValue == 1200m);
    }

    /// <summary>
    /// Verifies that positions are aggregated correctly across category, region, and sector
    /// dimensions - including that a security without an assigned category is grouped under the
    /// "Ohne Kategorie" (uncategorized) bucket rather than being dropped or misgrouped.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_MultipleCategoriesRegionsSectors_GroupsCorrectly()
    {
        var user = CreateUser();
        var category = new SecurityCategory(user.Id, "Aktien");
        _db.SecurityCategories.Add(category);

        var s1 = CreateSecurity(user.Id, "Apple", category.Id, "Nordamerika", "Technologie");
        var s2 = CreateSecurity(user.Id, "SAP", null, "Europa", "Technologie");

        AddBuyPosting(s1.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(s1.Id, DateTime.Today, 100m);
        AddBuyPosting(s2.Id, DateTime.Today.AddYears(-1), 500m, 5m);
        AddPrice(s2.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Contains(report.Structure.AssetAllocation, a => a.Label == "Aktien" && a.Value == 1000m);
        Assert.Contains(report.Structure.AssetAllocation, a => a.Label == "Ohne Kategorie" && a.Value == 500m);
        Assert.Contains(report.Structure.RegionalDistribution, r => r.Label == "Nordamerika" && r.Value == 1000m);
        Assert.Contains(report.Structure.RegionalDistribution, r => r.Label == "Europa" && r.Value == 500m);
        Assert.Single(report.Structure.SectorDistribution, sc => sc.Label == "Technologie" && sc.Value == 1500m);
    }

    /// <summary>
    /// Verifies that a dividend posting in the current year is reflected in
    /// <c>Cashflow.NetDividendsCurrentYear</c>, confirming dividend income is picked up separately
    /// from the buy/sell postings that drive market value.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_WithDividends_CashflowCalculatedCorrectly()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddDividendPosting(security.Id, DateTime.Today, 42m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(42m, report.Cashflow.NetDividendsCurrentYear);
    }

    /// <summary>
    /// Verifies that a buy posting linked (via posting group) to a bank cash withdrawal is
    /// correctly attributed to the associated depot's cash account, so the liquidity ratio
    /// (cash balance versus total market value) reflects the actual depot cash rather than
    /// treating the withdrawal as unrelated to the security purchase.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_WithDepotCashPostingGroup_CalculatesLiquidityRatio()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        var account = await CreateAccountAsync(user.Id, 500m);
        var groupId = Guid.NewGuid();

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m, groupId);
        AddBankPosting(account.Id, groupId, DateTime.Today.AddYears(-1), -1000m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(1000m, report.Structure.TotalMarketValue);
        Assert.Equal(500m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(1000m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Equal(500m / 1500m, report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies that when the same cash account is linked to two different security purchase
    /// groups, its balance is counted once in the liquidity calculation rather than being summed
    /// once per linked group - a regression guard against double-counting shared account cash.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_MultipleSecurityGroupsForSameAccount_DeduplicatesCashBalance()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        var account = await CreateAccountAsync(user.Id, 250m);
        var groupA = Guid.NewGuid();
        var groupB = Guid.NewGuid();

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-2), 500m, 5m, groupA);
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 500m, 5m, groupB);
        AddBankPosting(account.Id, groupA, DateTime.Today.AddYears(-2), -500m);
        AddBankPosting(account.Id, groupB, DateTime.Today.AddYears(-1), -500m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(1000m, report.Structure.TotalMarketValue);
        Assert.Equal(250m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(1000m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Equal(250m / 1250m, report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies strict user-scoping of the liquidity calculation: another user's accounts, groups,
    /// and postings - even when they share a group id with the target user's own postings - must
    /// not contribute to the target user's cash balance or market value.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ForeignAccountsAndGroups_DoNotAffectLiquidityRatio()
    {
        var user = CreateUser();
        var otherUser = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        var otherSecurity = CreateSecurity(otherUser.Id, "SAP");
        var ownAccount = await CreateAccountAsync(user.Id, 200m, "Own Cash");
        var foreignAccount = await CreateAccountAsync(otherUser.Id, 900m, "Foreign Cash");
        var ownGroup = Guid.NewGuid();
        var foreignGroup = Guid.NewGuid();

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 800m, 8m, ownGroup);
        AddBankPosting(ownAccount.Id, ownGroup, DateTime.Today.AddYears(-1), -800m);
        AddBankPosting(foreignAccount.Id, ownGroup, DateTime.Today.AddYears(-1), -800m);
        AddBuyPosting(otherSecurity.Id, DateTime.Today.AddYears(-1), 500m, 5m, foreignGroup);
        AddBankPosting(foreignAccount.Id, foreignGroup, DateTime.Today.AddYears(-1), -500m);
        AddPrice(security.Id, DateTime.Today, 100m);
        AddPrice(otherSecurity.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(800m, report.Structure.TotalMarketValue);
        Assert.Equal(200m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(800m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Equal(200m / 1000m, report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies that when a user has no linked cash account at all, the liquidity ratio is reported
    /// as zero rather than null or an error - distinguishing "no cash available" from the
    /// "ratio cannot be computed" case covered by the negative/closed-position tests below.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_NoCashAccount_ReturnsZeroLiquidityRatio()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m, Guid.NewGuid());
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(0m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(1000m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Equal(0m, report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies that a negative depot cash balance (the account is overdrawn) makes the liquidity
    /// ratio unavailable (<see langword="null"/>) rather than returning a negative or misleading
    /// ratio value that would not make sense to a user reading the report.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_NegativeDepotCash_ReturnsUnavailableLiquidityRatio()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        var account = await CreateAccountAsync(user.Id, -1000m);
        var groupId = Guid.NewGuid();

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m, groupId);
        AddBankPosting(account.Id, groupId, DateTime.Today.AddYears(-1), -1000m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(1000m, report.Structure.TotalMarketValue);
        Assert.Equal(-1000m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(1000m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Null(report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies that once a position has been fully sold (zero market value) despite positive cash
    /// in the linked depot, the liquidity ratio is unavailable rather than reporting a nonsensical
    /// zero-over-cash figure - a ratio only makes sense while the position is still open.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ClosedPositionWithPositiveDepotCash_ReturnsUnavailableLiquidityRatio()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        var account = await CreateAccountAsync(user.Id, 500m);
        var groupId = Guid.NewGuid();

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m, groupId);
        AddBankPosting(account.Id, groupId, DateTime.Today.AddYears(-1), -1000m);
        AddSellPosting(security.Id, DateTime.Today, 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.Equal(500m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(0m, report.Cashflow.LiquidityTotalMarketValue);
        Assert.Null(report.Cashflow.LiquidityRatio);
    }

    /// <summary>
    /// Verifies that a user with a security defined but no postings at all gets a well-formed,
    /// entirely empty report (zero totals, empty collections) instead of a null-reference failure
    /// or throwing exception.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_NoPostings_ReturnsEmptyStructure()
    {
        var user = CreateUser();
        CreateSecurity(user.Id, "Apple");
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.Equal(0m, report.Structure.InvestedCapital);
        Assert.Empty(report.Structure.TopPositions);
        Assert.Empty(report.Structure.AssetAllocation);
    }

    /// <summary>
    /// Verifies core user-scoping: when two users each hold different securities, requesting one
    /// user's report returns only that user's position and never leaks the other user's holdings
    /// into the top-positions list.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_MultipleUsers_OnlyReturnsOwnData()
    {
        var userA = CreateUser();
        var userB = CreateUser();

        var securityA = CreateSecurity(userA.Id, "Apple");
        AddBuyPosting(securityA.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(securityA.Id, DateTime.Today, 100m);

        var securityB = CreateSecurity(userB.Id, "SAP");
        AddBuyPosting(securityB.Id, DateTime.Today.AddYears(-1), 5000m, 50m);
        AddPrice(securityB.Id, DateTime.Today, 200m);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var reportA = await _sut.GetPortfolioAnalysisReportAsync(userA.Id, CancellationToken.None);

        Assert.Equal(1000m, reportA.Structure.TotalMarketValue);
        Assert.Single(reportA.Structure.TopPositions, p => p.SecurityId == securityA.Id);
        Assert.DoesNotContain(reportA.Structure.TopPositions, p => p.SecurityId == securityB.Id);
    }

    /// <summary>
    /// Verifies that the full <c>AllPositions</c> list (as opposed to the capped top-positions list)
    /// contains every non-zero position sorted strictly by market value descending, so consumers of
    /// the full list can rely on ordering without re-sorting.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_AllPositions_ContainsAllNonZeroPositionsSortedByMarketValueDescending()
    {
        var user = CreateUser();

        var s1 = CreateSecurity(user.Id, "Apple");
        AddBuyPosting(s1.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(s1.Id, DateTime.Today, 100m); // market value 1000

        var s2 = CreateSecurity(user.Id, "SAP");
        AddBuyPosting(s2.Id, DateTime.Today.AddYears(-1), 500m, 5m);
        AddPrice(s2.Id, DateTime.Today, 300m); // market value 1500

        var s3 = CreateSecurity(user.Id, "Siemens");
        AddBuyPosting(s3.Id, DateTime.Today.AddYears(-1), 200m, 2m);
        AddPrice(s3.Id, DateTime.Today, 100m); // market value 200

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(3, (report.Structure.AllPositions).Count());
        TestAssert.ContainsInOrder(new[] { s2.Id, s1.Id, s3.Id }, report.Structure.AllPositions.Select(p => p.SecurityId));
        var marketValuesInOrder = report.Structure.AllPositions.Select(p => p.MarketValue).ToArray();
        Assert.Equal(marketValuesInOrder.OrderByDescending(x => x).ToArray(), marketValuesInOrder);
        Assert.All(report.Structure.AllPositions, p => Assert.True(p.MarketValue != 0m));
    }

    /// <summary>
    /// Verifies that with more than ten positions held, <c>TopPositions</c> is exactly the first ten
    /// entries of <c>AllPositions</c> in the same order - confirming the top-10 cap is a simple
    /// truncation of the already-sorted full list rather than a separately computed ranking.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_TopPositions_EqualsAllPositionsTakeTen()
    {
        var user = CreateUser();

        var securities = new List<Security>();
        for (int i = 0; i < 12; i++)
        {
            var security = CreateSecurity(user.Id, $"Security{i:D2}");
            securities.Add(security);
            decimal quantity = 1m;
            decimal price = 100m + i; // distinct market values, no ties
            AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), quantity * price, quantity);
            AddPrice(security.Id, DateTime.Today, price);
        }

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(12, (report.Structure.AllPositions).Count());
        Assert.Equal(10, (report.Structure.TopPositions).Count());
        TestAssert.EquivalentInOrder(report.Structure.AllPositions.Take(10), report.Structure.TopPositions);
    }

    /// <summary>
    /// Verifies FIFO lot tracking for the invested-capital breakdown: a fee posting linked to a buy
    /// via the same posting group is folded into that lot's total cost, the sum of all lots equals
    /// the security's total invested capital, and lots are ordered by purchase date descending -
    /// so the newest tax lot is shown first.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_InvestedCapitalBreakdown_LotsSumMatchesInvestedCapitalAndSortedByPurchaseDateDescending()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");

        var olderBuy = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id, DateTime.Today.AddYears(-2), -1000m, null, null, null, SecurityPostingSubType.Buy, 10m);
        var groupId = Guid.NewGuid();
        olderBuy.SetGroup(groupId);
        _db.Postings.Add(olderBuy);

        var linkedFee = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id, DateTime.Today.AddYears(-2), -10m, null, null, null, SecurityPostingSubType.Fee, null);
        linkedFee.SetGroup(groupId);
        _db.Postings.Add(linkedFee);

        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 500m, 5m); // newer lot, no fee
        AddPrice(security.Id, DateTime.Today, 100m);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        var breakdown = Assert.Single(report.Structure.InvestedCapitalBreakdown, b => b.SecurityId == security.Id);

        Assert.Equal(breakdown.InvestedCapital, breakdown.Lots.Sum(l => l.TotalCost));
        var purchaseDatesInOrder = breakdown.Lots.Select(l => l.PurchaseDate).ToArray();
        Assert.Equal(purchaseDatesInOrder.OrderByDescending(x => x).ToArray(), purchaseDatesInOrder);
    }

    /// <summary>
    /// Verifies that a security whose entire position has been sold off no longer appears in the
    /// invested-capital breakdown, since there is no remaining lot to attribute invested capital to
    /// once the FIFO quantity has been fully depleted.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_InvestedCapitalBreakdown_FullySoldSecurity_IsExcluded()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Apple");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-2), 1000m, 10m);
        AddSellPosting(security.Id, DateTime.Today.AddYears(-1), 1200m, 10m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.DoesNotContain(report.Structure.InvestedCapitalBreakdown, b => b.SecurityId == security.Id);
    }
    /// <summary>
    /// Verifies that a foreign-currency position is converted by division through foreign currency units
    /// per 1 EUR before aggregation, while EUR-denominated posting amounts are not converted a second time.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ForeignCurrencyPosition_ConvertsCurrentMarketValueToEur()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "US Stock", currencyCode: "USD");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((currency, date) =>
            currency == "USD" ? new FinanceManager.Application.Securities.FxRate(date, 1.25m, "Test") : new FinanceManager.Application.Securities.FxRate(date, 1m, "Fixed")));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(800m, report.Structure.TotalMarketValue);
        Assert.Equal(1000m, report.Structure.InvestedCapital);
        var quality = Assert.Single(report.FxQuality!.Positions);
        Assert.Equal(1000m, quality.NativeMarketValue);
        Assert.Equal(1.25m, quality.FxRatePerEur);
        Assert.Equal(800m, quality.EurMarketValue);
        Assert.Equal(DateTime.Today, quality.SecurityPriceDate);
        Assert.True(report.FxQuality.IsComplete);
    }

    /// <summary>
    /// Verifies mixed-currency aggregation against independent per-position recalculation.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_MixedCurrencies_MatchesIndependentPerPositionRecalculation()
    {
        var user = CreateUser();
        var usd = CreateSecurity(user.Id, "US Stock", region: "North America", sector: "Technology", currencyCode: "USD");
        var gbp = CreateSecurity(user.Id, "UK Stock", region: "Europe", sector: "Finance", currencyCode: "GBP");
        var chf = CreateSecurity(user.Id, "Swiss Stock", region: "Europe", sector: "Industrials", currencyCode: "CHF");
        var eur = CreateSecurity(user.Id, "EU Stock", region: "Europe", sector: "Technology", currencyCode: "EUR");
        AddBuyPosting(usd.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(usd.Id, DateTime.Today, 100m);
        AddBuyPosting(gbp.Id, DateTime.Today.AddYears(-1), 500m, 5m);
        AddPrice(gbp.Id, DateTime.Today, 100m);
        AddBuyPosting(chf.Id, DateTime.Today.AddYears(-1), 600m, 6m);
        AddPrice(chf.Id, DateTime.Today, 100m);
        AddBuyPosting(eur.Id, DateTime.Today.AddYears(-1), 400m, 4m);
        AddPrice(eur.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((currency, date) => currency switch
        {
            "USD" => new FinanceManager.Application.Securities.FxRate(date, 1.25m, "Test"),
            "GBP" => new FinanceManager.Application.Securities.FxRate(date, 0.80m, "Test"),
            "CHF" => new FinanceManager.Application.Securities.FxRate(date, 0.90m, "Test"),
            _ => new FinanceManager.Application.Securities.FxRate(date, 1m, "Fixed")
        }));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        decimal expected = (10m * 100m / 1.25m) + (5m * 100m / 0.80m) + (6m * 100m / 0.90m) + (4m * 100m);
        Assert.Equal(expected, report.Structure.TotalMarketValue);
        Assert.Equal(expected, report.Structure.AllPositions.Sum(p => p.MarketValue));
        Assert.InRange(report.Structure.AssetAllocation.Sum(s => s.Percentage), 0.999999m, 1.000001m);
        Assert.InRange(report.Structure.RegionalDistribution.Sum(s => s.Percentage), 0.999999m, 1.000001m);
        Assert.InRange(report.Structure.SectorDistribution.Sum(s => s.Percentage), 0.999999m, 1.000001m);
        Assert.Equal(4, report.FxQuality!.Positions.Count);
        Assert.True(report.FxQuality.IsComplete);
    }

    /// <summary>
    /// Verifies that EUR settlement amounts of a foreign-currency security are never converted a second time:
    /// trade flow, dividends after tax and fee-inclusive FIFO cost basis remain the stored EUR amounts.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ForeignCurrencyPosition_DoesNotConvertTransactionAmountsAgain()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "US Stock", currencyCode: "USD");
        var groupId = Guid.NewGuid();
        AddBuyPosting(security.Id, DateTime.Today, 1000m, 10m, groupId);
        var fee = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id, DateTime.Today, -10m, null, null, null, SecurityPostingSubType.Fee, null);
        fee.SetGroup(groupId);
        _db.Postings.Add(fee);
        AddDividendPosting(security.Id, DateTime.Today, 42m);
        _db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id, DateTime.Today, -7m, null, null, null, SecurityPostingSubType.Tax, null));
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((currency, date) =>
            currency == "USD" ? new FinanceManager.Application.Securities.FxRate(date, 2m, "Test") : new FinanceManager.Application.Securities.FxRate(date, 1m, "Fixed")));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(500m, report.Structure.TotalMarketValue);
        Assert.Equal(1010m, report.Structure.InvestedCapital);
        Assert.Equal(1000m, report.Cashflow.NetDepositsCurrentYear);
        Assert.Equal(35m, report.Cashflow.NetDividendsCurrentYear);
    }

    /// <summary>
    /// Verifies that an older fallback rate is used transparently with date, source and staleness metadata.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_FxFallbackRate_IsUsedAndReportedWithStaleness()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "US Stock", currencyCode: "USD");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var fallbackDate = DateTime.Today.AddDays(-3);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((currency, date) =>
        {
            if (currency != "USD") { return new FinanceManager.Application.Securities.FxRate(date, 1m, "Fixed"); }
            var rateDate = date < fallbackDate ? date : fallbackDate;
            return new FinanceManager.Application.Securities.FxRate(rateDate, 1.25m, "TestProvider");
        }));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(800m, report.Structure.TotalMarketValue);
        var position = Assert.Single(report.FxQuality!.Positions);
        Assert.True(position.FxRateIsFallback);
        Assert.Equal(fallbackDate, position.FxRateDate);
        Assert.Equal("TestProvider", position.FxRateSource);
        var usage = Assert.Single(report.FxQuality.RateUsages, u => u.CurrencyCode == "USD" && u.RequestedDate == DateTime.Today);
        Assert.True(usage.IsFallback);
        Assert.Equal(3, usage.StalenessDays);
        Assert.Equal("TestProvider", usage.Source);
    }

    /// <summary>
    /// Verifies the report-day estimate uses the latest security price known on the report date and
    /// transparently exposes that price date instead of accidentally consuming a future-dated price.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_FutureSecurityPrice_IsNotUsedForReportDayEstimate()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Future Priced Stock");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today.AddDays(-1), 100m);
        AddPrice(security.Id, DateTime.Today.AddDays(1), 200m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(1000m, report.Structure.TotalMarketValue);
        var quality = Assert.Single(report.FxQuality!.Positions);
        Assert.Equal(100m, quality.CurrentSecurityPrice);
        Assert.Equal(DateTime.Today.AddDays(-1), quality.SecurityPriceDate);
    }

    /// <summary>
    /// Verifies that a position without any usable FX rate is excluded transparently instead of
    /// silently aggregated with a 1:1 conversion.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_MissingFxRate_ExcludesPositionAndMarksReportIncomplete()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "US Stock", currencyCode: "USD");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((_, _) => null));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.Empty(report.Structure.AllPositions);
        Assert.False(report.FxQuality!.IsComplete);
        Assert.Equal(1, report.FxQuality.ExcludedPositionCount);
        var quality = Assert.Single(report.FxQuality.Positions);
        Assert.True(quality.IsExcluded);
        Assert.True(quality.MissingFxRate);
        Assert.Null(quality.EurMarketValue);
    }


    /// <summary>
    /// Verifies that a fully closed foreign-currency position does not require current-day FX coverage:
    /// it remains part of transaction-derived history and cashflows, creates no misleading current-position
    /// quality row and does not mark the report incomplete merely because no rate exists today.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ClosedForeignCurrencyPosition_DoesNotRequireCurrentFxCoverage()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "Closed US Stock", currencyCode: "USD");
        // Relative dates keep the scenario in the past, but near a year boundary they fall into
        // the previous year; the current-year cashflow expectation is therefore derived from the
        // actual booking years instead of assuming both postings always land in the report year.
        var buyDate = DateTime.Today.AddDays(-10);
        var sellDate = DateTime.Today.AddDays(-5);
        AddBuyPosting(security.Id, buyDate, 1000m, 10m);
        AddSellPosting(security.Id, sellDate, 1100m, 10m);
        AddPrice(security.Id, buyDate, 100m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((currency, date) =>
            currency == "USD" && date < DateTime.Today
                ? new FinanceManager.Application.Securities.FxRate(date, 1.25m, "Test")
                : null));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        var expectedNetDeposits = 0m;
        if (buyDate.Year == report.GeneratedUtc.Year) { expectedNetDeposits += 1000m; }
        if (sellDate.Year == report.GeneratedUtc.Year) { expectedNetDeposits -= 1100m; }
        Assert.Equal(expectedNetDeposits, report.Cashflow.NetDepositsCurrentYear);
        Assert.Equal(0, report.FxQuality!.ExcludedPositionCount);
        Assert.True(report.FxQuality.IsComplete);
        Assert.DoesNotContain(report.FxQuality.Positions, p => p.SecurityId == security.Id);
    }

    /// <summary>
    /// Verifies that a user-owned manual rate is used as fallback when the objective service has no rate.
    /// </summary>
    [Fact]
    public async Task GetPortfolioReport_ManualFxRate_IsUsedAndReported()
    {
        var user = CreateUser();
        var security = CreateSecurity(user.Id, "US Stock", currencyCode: "USD");
        AddBuyPosting(security.Id, DateTime.Today.AddYears(-1), 1000m, 10m);
        AddPrice(security.Id, DateTime.Today, 100m);
        _db.ManualCurrencyExchangeRates.Add(new ManualCurrencyExchangeRate(user.Id, "USD", DateTime.Today, 1.25m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = CreateSut(new FinanceManager.Tests.TestHelpers.TestFxRateService((_, _) => null));

        var report = await sut.GetPortfolioAnalysisReportAsync(user.Id, CancellationToken.None);

        Assert.Equal(800m, report.Structure.TotalMarketValue);
        var quality = Assert.Single(report.FxQuality!.Positions);
        Assert.True(quality.FxRateIsManual);
        Assert.Equal("Manual", quality.FxRateSource);
    }

}
