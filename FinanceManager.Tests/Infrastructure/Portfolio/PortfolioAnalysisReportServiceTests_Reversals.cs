using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Portfolio;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Portfolio;

/// <summary>
/// Regression tests for Issue #740 (reversal/cancellation semantics in the security analysis chain):
/// verifies that the portfolio analysis report resolves reversal pairs, remnants and phantom positions
/// correctly, using the real <see cref="SecurityReversalResolver"/> and <see cref="FifoCostBasisCalculator"/>
/// pipeline end-to-end against an in-memory <see cref="AppDbContext"/>.
/// </summary>
public sealed class PortfolioAnalysisReportServiceTests_Reversals : IDisposable
{
    private readonly AppDbContext _db;
    private readonly PortfolioAnalysisReportService _sut;

    /// <summary>Sets up a fresh in-memory <see cref="AppDbContext"/> and the real reversal-resolution pipeline.</summary>
    public PortfolioAnalysisReportServiceTests_Reversals()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);

        var fifo = new FifoCostBasisCalculator(NullLogger<FifoCostBasisCalculator>.Instance);
        var calc = new ReturnCalculationService(NullLogger<ReturnCalculationService>.Instance);
        var effectiveTransactions = new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance);
        _sut = new PortfolioAnalysisReportService(_db, fifo, calc, effectiveTransactions, FinanceManager.Tests.TestHelpers.TestFxRateService.EurIdentity());
    }

    /// <summary>Releases the in-memory <see cref="AppDbContext"/> used by each test.</summary>
    public void Dispose() => _db.Dispose();

    // Recent booking dates are deliberately placed strictly before the report date. Amount-based
    // current-year assertions must therefore follow the calendar year that the relative date actually
    // falls in: around a year boundary the strictly past date can belong to the previous year. On the
    // first day of a year no strictly past booking can already belong to that year, so the year-aware
    // expectation is the strongest calendar-invariant assertion possible for these cashflow tiles.
    private static decimal AmountIfBookedInReportYear(DateTime bookingDate, DateTime generatedUtc, decimal amount)
        => bookingDate.Year == generatedUtc.Year ? amount : 0m;

    private Security CreateSecurityFor(Guid ownerUserId, string name)
    {
        var security = new Security(ownerUserId, name, name.ToUpperInvariant(), null, null, "EUR", null);
        _db.Securities.Add(security);
        return security;
    }

    /// <summary>
    /// User A books a faulty buy with a linked fee, reverses both through the real storno link shape
    /// and rebooks the correct quantity and price with its own fee; user B only ever books the correct
    /// quantity, price and fee directly. Structure, performance (including the annual/monthly return
    /// series), cashflow (including net dividends) and depot development (including net flow and net
    /// dividends per year) must be numerically identical between the two users, confirming the
    /// equivalence "as if the faulty booking never existed". Bookings use a strictly past date and a
    /// market price so market value, annual/monthly series and depot development are not trivially empty;
    /// year-dependent cashflow is compared like-for-like regardless of the calendar year the date falls in.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldEqualReportWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var userA = new User($"user-a-{Guid.NewGuid():N}", "hash");
        var userB = new User($"user-b-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(userA);
        _db.Users.Add(userB);

        var securityA = CreateSecurityFor(userA.Id, "Apple");
        var securityB = CreateSecurityFor(userB.Id, "Apple");

        var bookingDate = DateTime.UtcNow.Date.AddDays(-1);
        var priceDate = bookingDate;

        var (faultyBuy, reversal, faultyFee, faultyFeeReversal) = SecurityReversalTestData.CreateLinkedPairWithFee(
            securityA.Id, bookingDate, SecurityPostingSubType.Buy, -500m, 50m,
            SecurityPostingSubType.Fee, -5m, userA.Id);
        _db.Postings.AddRange(faultyBuy, reversal, faultyFee, faultyFeeReversal);

        var rebooking = SecurityReversalTestData.CreatePosting(securityA.Id, bookingDate, SecurityPostingSubType.Buy, -600m, 60m);
        var rebookingFee = SecurityReversalTestData.CreatePosting(securityA.Id, bookingDate, SecurityPostingSubType.Fee, -6m, null, rebooking.GroupId);
        _db.Postings.Add(rebooking);
        _db.Postings.Add(rebookingFee);

        var correctBuyB = SecurityReversalTestData.CreatePosting(securityB.Id, bookingDate, SecurityPostingSubType.Buy, -600m, 60m);
        var correctFeeB = SecurityReversalTestData.CreatePosting(securityB.Id, bookingDate, SecurityPostingSubType.Fee, -6m, null, correctBuyB.GroupId);
        _db.Postings.Add(correctBuyB);
        _db.Postings.Add(correctFeeB);

        _db.SecurityPrices.Add(new SecurityPrice(securityA.Id, priceDate, 12.00m));
        _db.SecurityPrices.Add(new SecurityPrice(securityB.Id, priceDate, 12.00m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var reportA = await _sut.GetPortfolioAnalysisReportAsync(userA.Id, TestContext.Current.CancellationToken);
        var reportB = await _sut.GetPortfolioAnalysisReportAsync(userB.Id, TestContext.Current.CancellationToken);

        Assert.Equal(reportB.Structure.TotalMarketValue, reportA.Structure.TotalMarketValue);
        Assert.Equal(reportB.Structure.InvestedCapital, reportA.Structure.InvestedCapital);
        Assert.Equal(reportB.Structure.UnrealizedGainLoss, reportA.Structure.UnrealizedGainLoss);
        Assert.Equal(reportB.Performance.TimeWeightedReturn, reportA.Performance.TimeWeightedReturn);
        Assert.Equal(reportB.Performance.YtdReturn, reportA.Performance.YtdReturn);
        Assert.Equal(reportB.Performance.AnnualReturns, reportA.Performance.AnnualReturns);
        Assert.Equal(reportB.Performance.MonthlyReturns, reportA.Performance.MonthlyReturns);
        Assert.Equal(reportB.Cashflow.NetDepositsCurrentYear, reportA.Cashflow.NetDepositsCurrentYear);
        Assert.Equal(reportB.Cashflow.NetDividendsCurrentYear, reportA.Cashflow.NetDividendsCurrentYear);
        Assert.Equal(reportB.Cashflow.RealizedGainsCurrentYear, reportA.Cashflow.RealizedGainsCurrentYear);
        Assert.Equal(reportB.Cashflow.LiquidityRatio, reportA.Cashflow.LiquidityRatio);
        Assert.Equal(reportB.Cashflow.LiquidityCashBalance, reportA.Cashflow.LiquidityCashBalance);
        Assert.Equal(reportB.Cashflow.LiquidityTotalMarketValue, reportA.Cashflow.LiquidityTotalMarketValue);
        Assert.Equal(reportB.Risk, reportA.Risk);

        // Category/region/sector distribution: both securities are uncategorized, so both reports fall
        // into the same single "unknown" bucket for each dimension.
        Assert.Equal(reportB.Structure.AssetAllocation, reportA.Structure.AssetAllocation);
        Assert.Equal(reportB.Structure.RegionalDistribution, reportA.Structure.RegionalDistribution);
        Assert.Equal(reportB.Structure.SectorDistribution, reportA.Structure.SectorDistribution);

        // Position lists and lots carry a SecurityId that legitimately differs between the two users'
        // distinct securities, so they are compared field-by-field, excluding that one identifier.
        Assert.Equal(reportB.Structure.AllPositions.Count, reportA.Structure.AllPositions.Count);
        for (int i = 0; i < reportB.Structure.AllPositions.Count; i++)
        {
            var posB = reportB.Structure.AllPositions[i];
            var posA = reportA.Structure.AllPositions[i];
            Assert.Equal(posB.Name, posA.Name);
            Assert.Equal(posB.MarketValue, posA.MarketValue);
            Assert.Equal(posB.Percentage, posA.Percentage);
            Assert.Equal(posB.UnrealizedGainLoss, posA.UnrealizedGainLoss);
        }

        Assert.Equal(reportB.Structure.InvestedCapitalBreakdown.Count, reportA.Structure.InvestedCapitalBreakdown.Count);
        for (int i = 0; i < reportB.Structure.InvestedCapitalBreakdown.Count; i++)
        {
            var lotsB = reportB.Structure.InvestedCapitalBreakdown[i];
            var lotsA = reportA.Structure.InvestedCapitalBreakdown[i];
            Assert.Equal(lotsB.Name, lotsA.Name);
            Assert.Equal(lotsB.InvestedCapital, lotsA.InvestedCapital);
            Assert.Equal(lotsB.Lots.Count, lotsA.Lots.Count);
            for (int j = 0; j < lotsB.Lots.Count; j++)
            {
                Assert.Equal(lotsB.Lots[j].PurchaseDate, lotsA.Lots[j].PurchaseDate);
                Assert.Equal(lotsB.Lots[j].Quantity, lotsA.Lots[j].Quantity);
                Assert.Equal(lotsB.Lots[j].CostPerUnit, lotsA.Lots[j].CostPerUnit);
                Assert.Equal(lotsB.Lots[j].TotalCost, lotsA.Lots[j].TotalCost);
            }
        }

        Assert.Equal(reportB.DepotDevelopment.Years.Count, reportA.DepotDevelopment.Years.Count);
        for (int i = 0; i < reportB.DepotDevelopment.Years.Count; i++)
        {
            Assert.Equal(reportB.DepotDevelopment.Years[i].YearStartValue, reportA.DepotDevelopment.Years[i].YearStartValue);
            Assert.Equal(reportB.DepotDevelopment.Years[i].YearEndValue, reportA.DepotDevelopment.Years[i].YearEndValue);
            Assert.Equal(reportB.DepotDevelopment.Years[i].CumulativeInvestedCapital, reportA.DepotDevelopment.Years[i].CumulativeInvestedCapital);
            Assert.Equal(reportB.DepotDevelopment.Years[i].NetFlow, reportA.DepotDevelopment.Years[i].NetFlow);
            Assert.Equal(reportB.DepotDevelopment.Years[i].NetDividends, reportA.DepotDevelopment.Years[i].NetDividends);
        }

        Assert.Equal(1, reportA.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Buy).PairCount);
        Assert.Equal(1, reportA.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Fee).PairCount);
        Assert.Empty(reportA.DataQuality.Inconsistencies);
    }

    /// <summary>
    /// A fully reversed faulty buy is followed by an unrelated active buy and a sell. Realized gain and
    /// remaining FIFO lots must come only from the active buy; the reversed buy must not contribute any
    /// lot at all, as if it had never existed.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldConsumeOnlyActiveLots_WhenSellFollowsReversedBuy()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Consume-Active-Lots");

        var today = DateTime.UtcNow.Date;
        var faultyDate = today.AddDays(-3);
        var activeBuyDate = today.AddDays(-2);
        var sellDate = today.AddDays(-1);

        var (faultyBuy, reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, faultyDate, SecurityPostingSubType.Buy, -500m, 50m, user.Id);
        _db.Postings.AddRange(faultyBuy, reversal);

        var activeBuy = SecurityReversalTestData.CreatePosting(security.Id, activeBuyDate, SecurityPostingSubType.Buy, -200m, 20m);
        _db.Postings.Add(activeBuy);

        // Sells exactly half the active lot so the FIFO partial-consumption fraction (10/20) is exact
        // in decimal arithmetic; an uneven fraction (e.g. 10/30) would leave a non-zero rounding residue
        // unrelated to the reversal logic under test.
        var sell = SecurityReversalTestData.CreatePosting(security.Id, sellDate, SecurityPostingSubType.Sell, 150m, -10m);
        _db.Postings.Add(sell);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(100m, report.Structure.InvestedCapital);
        Assert.Equal(AmountIfBookedInReportYear(sellDate, report.GeneratedUtc, 50m), report.Cashflow.RealizedGainsCurrentYear, 8);
        Assert.Equal(1, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Buy).PairCount);
        Assert.Empty(report.DataQuality.Inconsistencies);

        var breakdown = Assert.Single(report.Structure.InvestedCapitalBreakdown);
        var lot = Assert.Single(breakdown.Lots);
        Assert.Equal(10m, lot.Quantity);
        Assert.Equal(100m, lot.TotalCost);
    }

    /// <summary>
    /// An active buy is sold and the sell itself is then fully reversed through a consistent pair. The
    /// reversed sell must not reduce the holding at all, neither in the FIFO structure nor in the
    /// year-end depot development, as if the sell had never been booked.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldKeepHolding_WhenSellWasReversed()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Buy-Sell-Reversed");

        var today = DateTime.UtcNow.Date;
        var buyDate = today.AddDays(-2);
        var sellDate = today.AddDays(-1);
        // Priced on the buy date itself: the report values the current year's row as of today, and the
        // strictly past price is therefore visible at that reference date on every calendar day.
        var priceDate = buyDate;

        var buy = SecurityReversalTestData.CreatePosting(security.Id, buyDate, SecurityPostingSubType.Buy, -400m, 40m);
        _db.Postings.Add(buy);

        var (sell, sellReversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, sellDate, SecurityPostingSubType.Sell, 225m, -15m, user.Id);
        _db.Postings.AddRange(sell, sellReversal);

        _db.SecurityPrices.Add(new SecurityPrice(security.Id, priceDate, 10m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(400m, report.Structure.InvestedCapital);
        Assert.Equal(400m, report.Structure.TotalMarketValue);
        Assert.Equal(0m, report.Structure.UnrealizedGainLoss);
        Assert.Equal(0m, report.Cashflow.RealizedGainsCurrentYear);
        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == report.GeneratedUtc.Year);
        Assert.Equal(400m, currentYearRow.YearEndValue);
        Assert.Equal(1, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Sell).PairCount);
        Assert.Empty(report.DataQuality.Inconsistencies);
    }

    /// <summary>
    /// A dividend-plus-tax group is fully reversed through two consistent pairs while a second,
    /// genuinely active dividend-plus-tax group of the same security remains booked. The cashflow tile
    /// and the depot development's net dividends must reflect only the active group.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldIgnoreDividendAndTax_WhenDividendGroupWasReversed()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Dividend-Group-Reversed");

        var today = DateTime.UtcNow.Date;
        var reversedDate = today.AddDays(-2);
        var activeDate = today.AddDays(-1);

        var (divOriginal, divReversal, taxOriginal, taxReversal) = SecurityReversalTestData.CreateLinkedPairWithFee(
            security.Id, reversedDate, SecurityPostingSubType.Dividend, 100m, null,
            SecurityPostingSubType.Tax, -20m, user.Id);
        _db.Postings.AddRange(divOriginal, divReversal, taxOriginal, taxReversal);

        var activeGroupId = Guid.NewGuid();
        var activeDividend = SecurityReversalTestData.CreatePosting(security.Id, activeDate, SecurityPostingSubType.Dividend, 50m, null, activeGroupId);
        var activeTax = SecurityReversalTestData.CreatePosting(security.Id, activeDate, SecurityPostingSubType.Tax, -10m, null, activeGroupId);
        _db.Postings.AddRange(activeDividend, activeTax);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(AmountIfBookedInReportYear(activeDate, report.GeneratedUtc, 40m), report.Cashflow.NetDividendsCurrentYear);
        var year = report.DepotDevelopment.Years.Single(y => y.Year == activeDate.Year);
        Assert.Equal(40m, year.NetDividends);

        Assert.Equal(1, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Dividend).PairCount);
        Assert.Equal(1, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Tax).PairCount);
        Assert.Empty(report.DataQuality.Inconsistencies);
    }

    /// <summary>
    /// An active dividend with a tax booking, together with an unrelated sell whose own linked tax
    /// (e.g. withheld capital-gains tax) is not grouped with any dividend, must yield the exact same
    /// net-dividend value in the cashflow tile and in the current year's depot development row (Issue
    /// #740 design: the tile and the current year's row must show the same value). Accepted known
    /// limitation around net-dividend tax attribution (confirmed by the user 2026-12-22): net dividends
    /// are computed without group assignment, so the sell's tax also reduces the figure - this test
    /// asserts that this reduction is at least applied identically in both places.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldMatchDepotDevelopmentNetDividends_WhenTaxWasBooked()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Dividend-With-Tax");

        var today = DateTime.UtcNow.Date;
        var date = today.AddDays(-1);
        var groupId = Guid.NewGuid();

        // An unrelated open anchor position keeps the yearly series extended into the report year even
        // when yesterday's dividend belongs to the previous calendar year at a year boundary.
        var anchorSecurity = CreateSecurityFor(user.Id, "Anchor");
        var anchorDate = today.AddDays(-10);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(anchorSecurity.Id, anchorDate, SecurityPostingSubType.Buy, -1m, 1m));
        _db.SecurityPrices.Add(new SecurityPrice(anchorSecurity.Id, anchorDate, 1m));

        var dividend = SecurityReversalTestData.CreatePosting(security.Id, date, SecurityPostingSubType.Dividend, 80m, null, groupId);
        var tax = SecurityReversalTestData.CreatePosting(security.Id, date, SecurityPostingSubType.Tax, -15m, null, groupId);
        _db.Postings.AddRange(dividend, tax);

        var sellGroupId = Guid.NewGuid();
        var buy = SecurityReversalTestData.CreatePosting(security.Id, date, SecurityPostingSubType.Buy, -500m, 10m);
        var sell = SecurityReversalTestData.CreatePosting(security.Id, date, SecurityPostingSubType.Sell, 550m, -10m, sellGroupId);
        var sellTax = SecurityReversalTestData.CreatePosting(security.Id, date, SecurityPostingSubType.Tax, -20m, null, sellGroupId);
        _db.Postings.AddRange(buy, sell, sellTax);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(AmountIfBookedInReportYear(date, report.GeneratedUtc, 45m), report.Cashflow.NetDividendsCurrentYear);
        var dividendYearRow = report.DepotDevelopment.Years.Single(y => y.Year == date.Year);
        Assert.Equal(45m, dividendYearRow.NetDividends);
        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == report.GeneratedUtc.Year);
        Assert.Equal(report.Cashflow.NetDividendsCurrentYear, currentYearRow.NetDividends);
    }

    /// <summary>
    /// A buy that is fully reversed through a consistent pair shares its <c>GroupId</c> with a bank
    /// counter-posting on a settlement account (mirroring how a real bank counter-posting is linked).
    /// Because the group is entirely inactive, the account's balance must not be included in the
    /// liquidity ratio's cash balance, unlike an unrelated, genuinely active position's account would be.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldIgnoreAccount_WhenOnlyReversedGroupsReferenceIt()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);

        var bankContact = new Contact(user.Id, "Bank", ContactType.Bank, null);
        _db.Contacts.Add(bankContact);
        var account = new Account(user.Id, AccountType.Giro, "Settlement", null, bankContact.Id);
        account.AdjustBalance(1000m);
        _db.Accounts.Add(account);

        var reversedSecurity = CreateSecurityFor(user.Id, "Reversed-Only");
        var activeSecurity = CreateSecurityFor(user.Id, "Active");

        var date = DateTime.UtcNow.Date.AddDays(-1);

        var (buy, reversal) = SecurityReversalTestData.CreateLinkedPair(
            reversedSecurity.Id, date, SecurityPostingSubType.Buy, -500m, 50m, user.Id);
        _db.Postings.AddRange(buy, reversal);

        var bankCounter = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, date, -500m);
        bankCounter.SetGroup(buy.GroupId);
        _db.Postings.Add(bankCounter);

        var activeBuy = SecurityReversalTestData.CreatePosting(activeSecurity.Id, date, SecurityPostingSubType.Buy, -100m, 10m);
        _db.Postings.Add(activeBuy);
        _db.SecurityPrices.Add(new SecurityPrice(activeSecurity.Id, date, 20m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(0m, report.Cashflow.LiquidityCashBalance);
        Assert.Equal(0m, report.Cashflow.LiquidityRatio);
        Assert.True(report.Cashflow.LiquidityTotalMarketValue > 0m);
    }

    /// <summary>
    /// Two mutually linked postings of the same sub-type carry the same sign on both sides instead of an
    /// exact negation ("Xtrackers" pattern of inconsistent reversal signs): the isolated bidirectional
    /// structure is still a complete pair, so both sides are eliminated and additionally diagnosed as a
    /// <see cref="SecurityDataInconsistencyKind.CounterpartMismatch"/> anomaly. No position is shown.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenPairSignsMismatch()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Xtrackers-Mismatch");

        var date = DateTime.UtcNow.Date.AddDays(-1);

        var (original, reversal) = SecurityReversalTestData.CreateMismatchedPair(
            security.Id, date, SecurityPostingSubType.Buy, -600m, 60m, -600m, 60m, user.Id);
        _db.Postings.AddRange(original, reversal);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.InvestedCapital);

        var row = Assert.Single(report.DataQuality.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, row.Kind);
        Assert.False(row.RemainsEffective);
        Assert.Equal(2, row.PostingCount);
        Assert.Equal(date, row.FirstDate);
        Assert.Equal(date, row.LastDate);
    }

    /// <summary>
    /// Only the reversal posting points back at the original (<c>ReversalForPostingId</c> set), while the
    /// original carries no reciprocal <c>ReversedByPostingId</c>. Both sides remain effective and are
    /// diagnosed as <see cref="SecurityDataInconsistencyKind.CounterpartNotLinkedBack"/>. Their quantities
    /// cancel to a phantom position, so no position is shown although the postings remain in the calculation.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenOnlyReversalIsLinked()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Reversal-Only-Linked");

        var date = DateTime.UtcNow.Date.AddDays(-1);

        var (original, reversal) = SecurityReversalTestData.CreateOneSidedReversalLink(
            security.Id, date, SecurityPostingSubType.Buy, -600m, 60m);
        _db.Postings.AddRange(original, reversal);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.NotEmpty(report.DepotDevelopment.Years);

        var row = report.DataQuality.Inconsistencies.Single(i => i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
        Assert.Equal(2, row.PostingCount);
        Assert.Contains(report.DataQuality.Inconsistencies, i => i.Kind == SecurityDataInconsistencyKind.PhantomPosition);
        Assert.Equal(date, row.FirstDate);
        Assert.Equal(date, row.LastDate);
    }

    /// <summary>
    /// Mirror direction of the previous test: only the original posting points at the reversal
    /// (<c>ReversedByPostingId</c> set), while the reversal carries no reciprocal
    /// <c>ReversalForPostingId</c>. Both sides still remain effective and are diagnosed as
    /// <see cref="SecurityDataInconsistencyKind.CounterpartNotLinkedBack"/>; the resulting position is phantom-zero.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenOnlyOriginalIsMarked()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Original-Only-Marked");

        var date = DateTime.UtcNow.Date.AddDays(-1);

        var (original, reversal) = SecurityReversalTestData.CreateReverseOneSidedReversalLink(
            security.Id, date, SecurityPostingSubType.Buy, -600m, 60m, user.Id);
        _db.Postings.AddRange(original, reversal);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.NotEmpty(report.DepotDevelopment.Years);

        var row = report.DataQuality.Inconsistencies.Single(i => i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
        Assert.Equal(2, row.PostingCount);
        Assert.Contains(report.DataQuality.Inconsistencies, i => i.Kind == SecurityDataInconsistencyKind.PhantomPosition);
        Assert.Equal(date, row.FirstDate);
        Assert.Equal(date, row.LastDate);
    }

    /// <summary>
    /// An active buy with a linked fee is accompanied by an unlinked negative-quantity reversal buy.
    /// The reversal remains effective without heuristic matching. Because positive open FIFO lots coexist
    /// with a non-positive net quantity, the position is phantom-zero; only the reversal posting itself is
    /// diagnosed, and no group-completeness finding is produced.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldReportUnlinkedReversalAndPhantomZero_WhenNegativeBuyIsUnlinked()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Unlinked-Negative-Buy");

        var today = DateTime.UtcNow.Date;
        var buyDate = today.AddDays(-2);
        var reversalDate = today.AddDays(-1);

        var activeBuy = SecurityReversalTestData.CreatePosting(security.Id, buyDate, SecurityPostingSubType.Buy, -200m, 20m);
        var fee = SecurityReversalTestData.CreatePosting(security.Id, buyDate, SecurityPostingSubType.Fee, -5m, null, activeBuy.GroupId);
        _db.Postings.AddRange(activeBuy, fee);

        var unlinkedReversal = SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, reversalDate, 500m, 50m);
        _db.Postings.Add(unlinkedReversal);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.InvestedCapital);

        var unlinkedRow = report.DataQuality.Inconsistencies.Single(i => i.Kind == SecurityDataInconsistencyKind.UnlinkedReversal);
        Assert.Equal(1, unlinkedRow.PostingCount);
        Assert.Contains(report.DataQuality.Inconsistencies, i => i.Kind == SecurityDataInconsistencyKind.PhantomPosition);
    }

    /// <summary>
    /// A faulty buy is followed by an unlinked reversal that exactly matches it by quantity and amount,
    /// then a rebooking. Without an explicit reversal link no cancellation is inferred: all postings remain
    /// effective, the position is the signed net quantity and FIFO cost basis still contains both positive buys.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldKeepBothPositiveBuyLots_WhenReversalIsUnlinked()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Rebooked-After-Unlinked-Reversal");

        var currentYear = DateTime.UtcNow.Year;
        var priorYear = currentYear - 1;

        var buyDate = new DateTime(priorYear, 3, 1);
        var reversalDate = new DateTime(priorYear, 6, 1);
        var rebookDate = DateTime.UtcNow.Date.AddDays(-1);

        var faultyBuy = SecurityReversalTestData.CreatePosting(security.Id, buyDate, SecurityPostingSubType.Buy, -400m, 40m);
        var reversal = SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, reversalDate, 400m, 40m);
        var rebooking = SecurityReversalTestData.CreatePosting(security.Id, rebookDate, SecurityPostingSubType.Buy, -440m, 40m);
        _db.Postings.AddRange(faultyBuy, reversal, rebooking);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(840m, report.Structure.InvestedCapital);
        var row = Assert.Single(report.DataQuality.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, row.Kind);
        Assert.Equal(1, row.PostingCount);
    }

    /// <summary>
    /// Two 30-share faulty buys in one fully closed year are followed by a single unlinked reversal of
    /// 60 shares (no explicit reversal link exists), then by a 60-share rebooking in the next fully closed
    /// year. No control-balance matching is applied: both faulty buys and the rebooking remain in FIFO cost
    /// basis. The signed net quantity at the end of the reversal year is zero with positive open lots,
    /// however, so the time series correctly shows a phantom-zero contribution there.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldKeepBothFaultyBuysEffective_WhenTwoBuysTogetherMatchReversalQuantity()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Rebooked-After-Unlinked-Reversal");

        var currentYear = DateTime.UtcNow.Year;
        var reversalYear = currentYear - 2;
        var rebookYear = currentYear - 1;

        var buy1Date = new DateTime(reversalYear, 1, 10);
        var buy2Date = new DateTime(reversalYear, 2, 10);
        var reversalDate = new DateTime(reversalYear, 3, 10);
        var rebookDate = new DateTime(rebookYear, 1, 10);

        var faultyBuy1 = SecurityReversalTestData.CreatePosting(security.Id, buy1Date, SecurityPostingSubType.Buy, -300m, 30m);
        var faultyBuy2 = SecurityReversalTestData.CreatePosting(security.Id, buy2Date, SecurityPostingSubType.Buy, -300m, 30m);
        var reversal = SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, reversalDate, 600m, 60m);
        var rebooking = SecurityReversalTestData.CreatePosting(security.Id, rebookDate, SecurityPostingSubType.Buy, -900m, 60m);
        _db.Postings.AddRange(faultyBuy1, faultyBuy2, reversal, rebooking);

        // Anchor security held continuously since before the faulty buys, so the depot development
        // series extends back to the reversal year and the rebooked security's own 0-share contribution
        // at that reference date can be isolated (its own Structure.InvestedCapital would otherwise
        // be masked by the portfolio-wide total).
        var anchorSecurity = CreateSecurityFor(user.Id, "Anchor");
        var anchorBuyDate = new DateTime(reversalYear - 2, 1, 1);
        var anchorPriceDate = new DateTime(reversalYear, 12, 1);
        var anchorBuy = SecurityReversalTestData.CreatePosting(anchorSecurity.Id, anchorBuyDate, SecurityPostingSubType.Buy, -50m, 5m);
        _db.Postings.Add(anchorBuy);
        _db.SecurityPrices.Add(new SecurityPrice(anchorSecurity.Id, anchorPriceDate, 8m));

        // A price for the rebooked security itself, so its 0-share contribution below is actually
        // proven rather than trivially true because of a missing price (any retained share would
        // show up as a nonzero value and make the YearEndValue assertion fail).
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, anchorPriceDate, 10m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        var mainBreakdown = report.Structure.InvestedCapitalBreakdown.Single(b => b.SecurityId == security.Id);
        Assert.Equal(1_500m, mainBreakdown.InvestedCapital);

        var endOfReversalYearRow = report.DepotDevelopment.Years.Single(y => y.Year == reversalYear);
        Assert.Equal(40m, endOfReversalYearRow.YearEndValue); // anchor's 5 shares * 8 only; the main security contributes 0

        var row = report.DataQuality.Inconsistencies.Single(i => i.SecurityId == security.Id);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, row.Kind);
        Assert.Equal(1, row.PostingCount);
    }

    /// <summary>
    /// Counter-example scenario: a buy is partially, unlinkedly reversed in a prior year, then all
    /// remaining shares are sold in the current year. No positional trim is applied: the signed net
    /// quantity becomes zero while a positive FIFO remainder exists, which is exactly the phantom-position
    /// case and therefore leaves no displayed position.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldShowNoPosition_WhenSellFollowsUnlinkedPartialReversal()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Partial-Unlinked-Reversal");

        var currentYear = DateTime.UtcNow.Year;
        var priorYear = currentYear - 1;
        var buyDate = new DateTime(priorYear, 2, 1);
        var reversalDate = new DateTime(priorYear, 5, 1);
        // Must not be in the future relative to the real "today": GetYearReferenceDate evaluates the
        // current year's row as of today (not year-end) while shares are still held, so a sell dated
        // after today would leave the shares reported as still held before that date arrives each year.
        var sellDate = DateTime.UtcNow.Date;
        var priceDate = new DateTime(priorYear, 12, 1);

        var buy = SecurityReversalTestData.CreatePosting(security.Id, buyDate, SecurityPostingSubType.Buy, -600m, 60m);
        var reversal = SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, reversalDate, 100m, 10m);
        var sell = SecurityReversalTestData.CreatePosting(security.Id, sellDate, SecurityPostingSubType.Sell, 550m, -50m);
        _db.Postings.AddRange(buy, reversal, sell);

        _db.SecurityPrices.Add(new SecurityPrice(security.Id, priceDate, 9m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.TotalMarketValue);

        var priorYearRow = report.DepotDevelopment.Years.Single(y => y.Year == priorYear);
        Assert.Equal(450m, priorYearRow.YearEndValue); // signed net position of 50 shares * 9; the FIFO lot itself remains untrimmed

        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == currentYear);
        Assert.Equal(0m, currentYearRow.YearEndValue);

        Assert.Equal(50m, report.Cashflow.RealizedGainsCurrentYear, 8);

        var row = report.DataQuality.Inconsistencies.Single(i => i.Kind == SecurityDataInconsistencyKind.UnlinkedReversal);
        Assert.Equal(1, row.PostingCount);
        Assert.Equal(reversalDate, row.FirstDate);
        Assert.Equal(reversalDate, row.LastDate);
        Assert.Contains(report.DataQuality.Inconsistencies, i => i.Kind == SecurityDataInconsistencyKind.PhantomPosition);
    }

    /// <summary>
    /// Counter-example scenario, each posting in its own fully closed calendar year: a sell precedes an
    /// unlinked reversal. No control-balance matching, exclusion or trim is applied: all positive buys stay
    /// in FIFO cost basis, while the position quantity remains the signed net quantity. At the end of the
    /// reversal year the net quantity is zero despite open lots (phantom-zero); after the later buy it is positive again.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldKeepAllBuysEffective_WhenSellPrecedesUnlinkedReversal()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Sell-Before-Unlinked-Reversal");

        var currentYear = DateTime.UtcNow.Year;
        var y1 = new DateTime(currentYear - 5, 3, 1);
        var y2 = new DateTime(currentYear - 4, 3, 1);
        var y3 = new DateTime(currentYear - 3, 3, 1);
        var y4 = new DateTime(currentYear - 2, 3, 1);
        var y5 = new DateTime(currentYear - 1, 3, 1);
        var earlyPriceDate = new DateTime(currentYear - 3, 12, 1);
        var priceDate = new DateTime(currentYear - 1, 12, 1);

        var buy1 = SecurityReversalTestData.CreatePosting(security.Id, y1, SecurityPostingSubType.Buy, -600m, 60m);
        var buy2 = SecurityReversalTestData.CreatePosting(security.Id, y2, SecurityPostingSubType.Buy, -120m, 10m);
        var sell = SecurityReversalTestData.CreatePosting(security.Id, y3, SecurityPostingSubType.Sell, 240m, -20m);
        var reversal = SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, y4, 520m, 50m);
        var buy3 = SecurityReversalTestData.CreatePosting(security.Id, y5, SecurityPostingSubType.Buy, -330m, 30m);

        _db.Postings.AddRange(buy1, buy2, sell, reversal, buy3);
        // Price at the end of the storno year itself: without it, a 0 value there would be trivially
        // true from the missing price alone instead of proving that the still-effective but phantom-covered lots contribute no position.
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, earlyPriceDate, 9m));
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, priceDate, 11m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Single(report.Structure.AllPositions);
        Assert.Equal(850m, report.Structure.InvestedCapital);
        Assert.Equal(330m, report.Structure.TotalMarketValue); // 30 shares * price 11

        var y4Row = report.DepotDevelopment.Years.Single(y => y.Year == currentYear - 2);
        Assert.Equal(0m, y4Row.YearEndValue);

        // The later, unrelated buy3 (30 shares) must appear in the time series too, not only in the
        // live structure snapshot.
        var y5Row = report.DepotDevelopment.Years.Single(y => y.Year == currentYear - 1);
        Assert.Equal(330m, y5Row.YearEndValue); // 30 shares * price 11

        var row = Assert.Single(report.DataQuality.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, row.Kind);
        Assert.Equal(1, row.PostingCount);
    }

    /// <summary>
    /// A replaced preliminary posting combined with the real buy that replaced it:
    /// position, FIFO lots and the time series must come only from the real buy, exactly one eliminated
    /// pair must be reported and there must be no inconsistency.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldCountBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Preliminary-Replaced");

        var bookingDate = DateTime.UtcNow.Date.AddDays(-1);
        // Priced on the booking date itself: the report values the current year's row as of today, and the
        // strictly past price is therefore visible at that reference date on every calendar day.
        var priceDate = bookingDate;

        var (preliminary, replacement) = SecurityReversalTestData.CreatePreliminaryReplacement(
            security.Id, bookingDate, SecurityPostingSubType.Buy, 5m);
        _db.Postings.AddRange(preliminary, replacement);

        var realBuy = SecurityReversalTestData.CreatePosting(security.Id, bookingDate, SecurityPostingSubType.Buy, -250m, 5m);
        _db.Postings.Add(realBuy);

        _db.SecurityPrices.Add(new SecurityPrice(security.Id, priceDate, 60m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(250m, report.Structure.InvestedCapital);
        Assert.Equal(300m, report.Structure.TotalMarketValue); // 5 shares * 60
        Assert.Equal(1, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Buy).PairCount);
        Assert.Empty(report.DataQuality.Inconsistencies);

        var breakdown = report.Structure.InvestedCapitalBreakdown.Single(b => b.SecurityId == security.Id);
        var lot = Assert.Single(breakdown.Lots);
        Assert.Equal(bookingDate, lot.PurchaseDate);
        Assert.Equal(5m, lot.Quantity);
        Assert.Equal(250m, lot.TotalCost);

        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == report.GeneratedUtc.Year);
        Assert.Equal(300m, currentYearRow.YearEndValue); // 5 shares * 60, from the real buy alone
    }

    /// <summary>
    /// "Xtrackers" pattern with consistent reversal pairs: buys starting in 2021 are fully sold,
    /// while two independently, consistently reversed recent buys (60 shares together) are present in the
    /// booking chain. The net holding must be exactly 0, there must be no position and no
    /// inconsistency (consistent pairs never produce a warning), exactly two eliminated buy pairs must be
    /// reported, and the realized gain must come only from the genuinely active 2021 trade, excluding the
    /// reversed 60 shares entirely.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldShowNoPositionAndNoWarning_WhenXtrackersChainIsConsistent()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Xtrackers-Consistent");

        var today = DateTime.UtcNow.Date;
        var originalBuyDate = new DateTime(2021, 1, 10);
        var reversedPair1Date = today.AddDays(-3);
        var reversedPair2Date = today.AddDays(-2);
        var sellDate = today.AddDays(-1);

        var originalBuy = SecurityReversalTestData.CreatePosting(security.Id, originalBuyDate, SecurityPostingSubType.Buy, -600m, 60m);
        var fullSell = SecurityReversalTestData.CreatePosting(security.Id, sellDate, SecurityPostingSubType.Sell, 700m, -60m);
        _db.Postings.AddRange(originalBuy, fullSell);

        var (reversedBuy1, reversedBuy1Reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, reversedPair1Date, SecurityPostingSubType.Buy, -310m, 30m, user.Id);
        var (reversedBuy2, reversedBuy2Reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, reversedPair2Date, SecurityPostingSubType.Buy, -290m, 30m, user.Id);
        _db.Postings.AddRange(reversedBuy1, reversedBuy1Reversal, reversedBuy2, reversedBuy2Reversal);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.TotalMarketValue);
        Assert.Equal(0m, report.Structure.InvestedCapital);
        Assert.Equal(AmountIfBookedInReportYear(sellDate, report.GeneratedUtc, 100m), report.Cashflow.RealizedGainsCurrentYear);
        Assert.Equal(2, report.DataQuality.EliminatedPairs.Single(p => p.Type == SecurityPostingSubType.Buy).PairCount);
        Assert.Empty(report.DataQuality.Inconsistencies);
    }

    /// <summary>
    /// A sell with no prior buy (pure oversell, unrelated to any reversal) is followed by two ordinary
    /// buys. The net active quantity is zero despite the two buys having open lots, so
    /// <see cref="FifoCostBasisCalculator"/> must discard them as a phantom position: no position, no
    /// invested capital, exactly one <see cref="SecurityDataInconsistencyKind.PhantomPosition"/> row
    /// counting only the two open-lot buys (not the sell), spanning their two dates. The depot
    /// development's net flow must still include all three postings.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldReportPhantomPosition_WhenActiveQuantityIsZeroButLotsRemain()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Phantom-No-Reversal");

        var today = DateTime.UtcNow.Date;
        var day1 = today.AddDays(-3);
        var day2 = today.AddDays(-2);
        var day3 = today.AddDays(-1);

        var sell = SecurityReversalTestData.CreatePosting(security.Id, day1, SecurityPostingSubType.Sell, 150m, -10m);
        var buy1 = SecurityReversalTestData.CreatePosting(security.Id, day2, SecurityPostingSubType.Buy, -44m, 4m);
        var buy2 = SecurityReversalTestData.CreatePosting(security.Id, day3, SecurityPostingSubType.Buy, -66m, 6m);
        _db.Postings.AddRange(sell, buy1, buy2);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Empty(report.Structure.AllPositions);
        Assert.Equal(0m, report.Structure.InvestedCapital);

        var row = Assert.Single(report.DataQuality.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.PhantomPosition, row.Kind);
        Assert.Equal(2, row.PostingCount);
        Assert.Equal(day2, row.FirstDate);
        Assert.Equal(day3, row.LastDate);

        var expectedNetFlowByYear = new[]
        {
            (Date: day1, Flow: -150m),
            (Date: day2, Flow: 44m),
            (Date: day3, Flow: 66m)
        }
            .GroupBy(x => x.Date.Year)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Flow));
        foreach (var yearRow in report.DepotDevelopment.Years)
        {
            Assert.Equal(expectedNetFlowByYear.GetValueOrDefault(yearRow.Year), yearRow.NetFlow);
        }
        Assert.Equal(-40m, report.DepotDevelopment.Years.Sum(y => y.NetFlow)); // |-44| + |-66| - 150
    }

    /// <summary>
    /// Validates that eliminating consistent reversal pairs never introduces decimal drift, using the
    /// fractional share quantities of a real-world "STOXX"-style correction chain: a base buy, two
    /// independently reversed correction postings of the same quantity that fully cancel out, and a
    /// final adjustment buy added on top of the base quantity with exact decimal arithmetic.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldYieldValidatedQuantity_WhenStoxxCorrectionChainExists()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Correction-Chain-stoxx");

        var today = DateTime.UtcNow.Date;
        var d1 = today.AddDays(-4);
        var d2 = today.AddDays(-3);
        var d3 = today.AddDays(-2);
        var d4 = today.AddDays(-1);

        const decimal baseQty = 166.61152m;
        const decimal correctionQty = 1.77362m;
        const decimal adjustmentQty = 1.51837m;
        var expectedQuantity = baseQty + adjustmentQty; // 168.12989: both correction cycles cancel out

        var baseBuy = SecurityReversalTestData.CreatePosting(security.Id, d1, SecurityPostingSubType.Buy, -baseQty, baseQty);
        _db.Postings.Add(baseBuy);

        var (correction1, correction1Reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, d2, SecurityPostingSubType.Buy, -correctionQty, correctionQty, user.Id);
        var (correction2, correction2Reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, d3, SecurityPostingSubType.Buy, -correctionQty, correctionQty, user.Id);
        _db.Postings.AddRange(correction1, correction1Reversal, correction2, correction2Reversal);

        var adjustment = SecurityReversalTestData.CreatePosting(security.Id, d4, SecurityPostingSubType.Buy, -adjustmentQty, adjustmentQty);
        _db.Postings.Add(adjustment);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        var breakdown = Assert.Single(report.Structure.InvestedCapitalBreakdown);
        var totalQuantity = breakdown.Lots.Sum(l => l.Quantity);
        Assert.Equal(expectedQuantity, totalQuantity);
    }

    /// <summary>
    /// Validates that eliminating consistent reversal pairs never introduces decimal drift, using the
    /// fractional share quantities of a real-world "MSCI EM"-style correction chain: a base buy, one
    /// independently reversed correction posting that fully cancels out, and a final rebooking added
    /// on top of the base quantity with exact decimal arithmetic.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldYieldValidatedQuantity_WhenMsciEmCorrectionChainExists()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Correction-Chain-msci-em");

        var today = DateTime.UtcNow.Date;
        var d1 = today.AddDays(-3);
        var d2 = today.AddDays(-2);
        var d3 = today.AddDays(-1);

        const decimal baseQty = 43.58226m;
        const decimal correctionQty = 17.7235m;
        const decimal rebookQty = 17.72358m;
        var expectedQuantity = baseQty + rebookQty; // 61.30584

        var baseBuy = SecurityReversalTestData.CreatePosting(security.Id, d1, SecurityPostingSubType.Buy, -baseQty, baseQty);
        _db.Postings.Add(baseBuy);

        var (correction, correctionReversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, d2, SecurityPostingSubType.Buy, -correctionQty, correctionQty, user.Id);
        _db.Postings.AddRange(correction, correctionReversal);

        var rebooking = SecurityReversalTestData.CreatePosting(security.Id, d3, SecurityPostingSubType.Buy, -rebookQty, rebookQty);
        _db.Postings.Add(rebooking);

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        var breakdown = Assert.Single(report.Structure.InvestedCapitalBreakdown);
        var totalQuantity = breakdown.Lots.Sum(l => l.Quantity);
        Assert.Equal(expectedQuantity, totalQuantity);
    }

    /// <summary>
    /// A negative net position without open FIFO lots is still a visible open position in the depot
    /// development: the series extends to the current year and keeps the negative market value signed
    /// instead of ending the series at the last transaction year.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldExtendDepotDevelopment_WhenNegativePositionWithoutLotsExists()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "Negative-Series");

        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, bookingDate, 600m, 60m));
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, bookingDate.AddDays(1), 5m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        var position = Assert.Single(report.Structure.AllPositions);
        Assert.Equal(-300m, position.MarketValue);

        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == DateTime.UtcNow.Year);
        Assert.True(currentYearRow.IsYtd);
        Assert.Equal(-300m, currentYearRow.YearEndValue);
    }

    /// <summary>
    /// Positive and negative positions of different securities must not cancel each other when the
    /// report decides whether positions are still open; otherwise a visible inconsistent negative
    /// position would wrongly end the yearly series at its last booking year.
    /// </summary>
    [Fact]
    public async Task GetPortfolioAnalysisReportAsync_ShouldExtendDepotDevelopment_WhenPositiveAndNegativePositionsNetToZeroAcrossSecurities()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var positiveSecurity = CreateSecurityFor(user.Id, "Positive-Series");
        var negativeSecurity = CreateSecurityFor(user.Id, "Negative-Series-Cancel");

        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(positiveSecurity.Id, bookingDate, SecurityPostingSubType.Buy, -600m, 60m));
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(negativeSecurity.Id, bookingDate, 600m, 60m));
        _db.SecurityPrices.Add(new SecurityPrice(positiveSecurity.Id, bookingDate.AddDays(1), 5m));
        _db.SecurityPrices.Add(new SecurityPrice(negativeSecurity.Id, bookingDate.AddDays(1), 5m));

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var report = await _sut.GetPortfolioAnalysisReportAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.Equal(2, report.Structure.AllPositions.Count);
        var currentYearRow = report.DepotDevelopment.Years.Single(y => y.Year == DateTime.UtcNow.Year);
        Assert.True(currentYearRow.IsYtd);
    }
}
