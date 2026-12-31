using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Portfolio;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Securities.ReturnAnalysis;

/// <summary>
/// Regression tests for Issue #740 (Storno-Semantik in der Wertpapier-Analysekette): verifies that the
/// portfolio report (<see cref="PortfolioAnalysisReportService"/>) and the single-security return
/// analysis (<see cref="ReturnAnalysisService"/>) stay numerically consistent on holdings, invested
/// capital, realized gains and net dividends now that both share <see cref="EffectiveSecurityTransactionService"/>.
/// Period-return formulas are explicitly excluded: the portfolio report weights cashflows at a flat 0.5,
/// the single-security analysis day-precisely.
/// </summary>
public sealed class SecurityAnalysisConsistencyTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _memoryCache;
    private readonly PortfolioAnalysisReportService _portfolioSut;
    private readonly ReturnAnalysisService _securitySut;

    /// <summary>Sets up a fresh in-memory <see cref="AppDbContext"/> and both real analysis services, sharing the reversal-resolution pipeline.</summary>
    public SecurityAnalysisConsistencyTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

        var fifo = new FifoCostBasisCalculator(NullLogger<FifoCostBasisCalculator>.Instance);
        var calc = new ReturnCalculationService(NullLogger<ReturnCalculationService>.Instance);
        var effectiveTransactions = new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance);

        _portfolioSut = new PortfolioAnalysisReportService(_db, fifo, calc, effectiveTransactions, FinanceManager.Tests.TestHelpers.TestFxRateService.EurIdentity());
        _securitySut = new ReturnAnalysisService(
            _db,
            calc,
            fifo,
            new MemoryReturnAnalysisCache(_memoryCache),
            NullLogger<ReturnAnalysisService>.Instance,
            new TestReturnAnalysisLocalizer(),
            effectiveTransactions);
    }

    /// <summary>Releases the in-memory <see cref="AppDbContext"/> and memory cache used by each test.</summary>
    public void Dispose()
    {
        _memoryCache.Dispose();
        _db.Dispose();
    }

    private Security CreateSecurityFor(Guid ownerUserId, string name)
    {
        var security = new Security(ownerUserId, name, name.ToUpperInvariant(), null, null, "EUR", null);
        _db.Securities.Add(security);
        return security;
    }

    private static Posting Buy(Guid securityId, DateTime date, decimal amount, decimal quantity)
        => SecurityReversalTestData.CreatePosting(securityId, date, SecurityPostingSubType.Buy, amount, quantity);

    private static Posting Sell(Guid securityId, DateTime date, decimal amount, decimal quantity)
        => SecurityReversalTestData.CreatePosting(securityId, date, SecurityPostingSubType.Sell, amount, -quantity);

    /// <summary>A plain, unreversed dividend+tax group for the given security, dated today, so the current-year
    /// net-dividends comparison between both analysis paths is non-trivial (not 0 compared against 0).</summary>
    /// <param name="securityId">The security to book the dividend and its tax for.</param>
    private void AddCurrentYearDividend(Guid securityId)
    {
        var group = Guid.NewGuid();
        var dividend = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            DateTime.UtcNow.Date, 100m, null, null, null, SecurityPostingSubType.Dividend, null);
        dividend.SetGroup(group);
        var tax = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            DateTime.UtcNow.Date, -20m, null, null, null, SecurityPostingSubType.Tax, null);
        tax.SetGroup(group);
        _db.Postings.Add(dividend);
        _db.Postings.Add(tax);
    }

    /// <summary>Scenario identifiers exercised by <see cref="Analyses_ShouldAgreeOnHoldingsAndCashflows_WhenReversalsExist"/>.</summary>
    /// <returns>Theory data of scenario names.</returns>
    public static TheoryData<string> Scenarios => new()
    {
        "ConsistentChain",
        "UnlinkedReversalWithLaterSell",
        "TwoBuysSellReversalAndRebuy",
    };

    /// <summary>
    /// For one security owned by one user, the portfolio report and the single-security analysis must
    /// agree on holdings, invested capital and (current-year) net dividends in every scenario, and on
    /// realized gains whenever the realization event itself falls in the current year.
    /// </summary>
    /// <param name="scenario">Scenario identifier selecting the posting chain to build.</param>
    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task Analyses_ShouldAgreeOnHoldingsAndCashflows_WhenReversalsExist(string scenario)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "ConsistencyCo");

        // Every scenario below realizes its gain in a current-year sell, so the portfolio's current-year
        // field and the single-security analysis' all-time field are always directly comparable.
        switch (scenario)
        {
            case "ConsistentChain":
                {
                    var bookingDate = DateTime.UtcNow.Date;
                    var (faultyBuy, reversal) = SecurityReversalTestData.CreateLinkedPair(
                        security.Id, bookingDate, SecurityPostingSubType.Buy, -500m, 50m, user.Id);
                    _db.Postings.Add(faultyBuy);
                    _db.Postings.Add(reversal);
                    _db.Postings.Add(Buy(security.Id, bookingDate, -600m, 60m));
                    _db.Postings.Add(Sell(security.Id, bookingDate, 150m, 10m));
                    break;
                }

            case "UnlinkedReversalWithLaterSell":
                {
                    var lastYear = new DateTime(DateTime.UtcNow.Year - 1, 6, 15);
                    var today = DateTime.UtcNow.Date;
                    _db.Postings.Add(Buy(security.Id, lastYear, -600m, 60m));
                    _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, lastYear, 100m, 10m));
                    _db.Postings.Add(Sell(security.Id, today, 550m, 50m));
                    break;
                }

            case "TwoBuysSellReversalAndRebuy":
                {
                    int year = DateTime.UtcNow.Year;
                    // The two buys stay in earlier years (irrelevant to the resolver, which only depends on
                    // relative chronological order); the sell, the unlinked reversal and the later buy are all
                    // dated within the current year, so the realized gain from the sell is comparable above.
                    _db.Postings.Add(Buy(security.Id, new DateTime(year - 5, 3, 1), -600m, 60m));
                    _db.Postings.Add(Buy(security.Id, new DateTime(year - 4, 3, 1), -120m, 10m));
                    _db.Postings.Add(Sell(security.Id, new DateTime(year, 1, 10), 240m, 20m));
                    _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, new DateTime(year, 1, 20), 520m, 50m));
                    _db.Postings.Add(Buy(security.Id, new DateTime(year, 1, 30), -330m, 30m));
                    break;
                }

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown scenario.");
        }

        // Every scenario also books a plain, unreversed current-year dividend, so the net-dividends
        // comparison below is a genuine cross-check instead of a trivial 0-against-0 match.
        AddCurrentYearDividend(security.Id);

        _db.SecurityPrices.Add(new SecurityPrice(security.Id, DateTime.UtcNow.Date, 10m));
        await _db.SaveChangesAsync(ct);

        var portfolioReport = await _portfolioSut.GetPortfolioAnalysisReportAsync(user.Id, ct);
        var summary = await _securitySut.GetReturnSummaryAsync(security.Id, user.Id, ct);
        var detailed = await _securitySut.GetDetailedMetricsAsync(security.Id, user.Id, ct);

        Assert.NotNull(summary);
        Assert.NotNull(detailed);

        // Holdings: both paths price the same security from the same single SecurityPrices row, so the
        // market value comparison also proves the implied share counts agree.
        Assert.Equal(summary.CurrentMarketValue, portfolioReport.Structure.TotalMarketValue);
        decimal impliedSharesFromPortfolio = portfolioReport.Structure.TotalMarketValue / 10m;
        Assert.Equal(summary.TotalSharesHeld, impliedSharesFromPortfolio);

        // Invested capital: FIFO cost basis of currently held shares, identical formula on both paths.
        Assert.Equal(summary.InvestedCapital, portfolioReport.Structure.InvestedCapital);

        // Net dividends: every scenario books one plain current-year dividend, so the all-time
        // single-security figure and the portfolio's current-year figure are a genuine, non-trivial match.
        Assert.Equal(summary.NetDividends, portfolioReport.Cashflow.NetDividendsCurrentYear);

        Assert.Equal(detailed.RealizedGains, portfolioReport.Cashflow.RealizedGainsCurrentYear);
    }
}
