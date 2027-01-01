using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Securities.ReturnAnalysis;

/// <summary>
/// Regression tests for Issue #740 (Storno-Semantik in der Wertpapier-Analysekette): verifies that the
/// single-security return analysis (<see cref="ReturnAnalysisService"/>) reaches the same equivalence
/// "as if the faulty booking never existed" that the portfolio report already proves, using the real
/// <see cref="SecurityReversalResolver"/> pipeline end-to-end via <see cref="EffectiveSecurityTransactionService"/>.
/// </summary>
public sealed class ReturnAnalysisServiceTests_Reversals : IDisposable
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _memoryCache;
    private readonly ReturnAnalysisService _sut;

    /// <summary>Sets up a fresh in-memory <see cref="AppDbContext"/> and the real reversal-resolution pipeline.</summary>
    public ReturnAnalysisServiceTests_Reversals()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

        var fifo = new FifoCostBasisCalculator(NullLogger<FifoCostBasisCalculator>.Instance);
        var calc = new ReturnCalculationService(NullLogger<ReturnCalculationService>.Instance);
        var effectiveTransactions = new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance);

        _sut = new ReturnAnalysisService(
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

    private static Posting Simple(Guid securityId, DateTime date, SecurityPostingSubType type, decimal amount, decimal? quantity)
        => SecurityReversalTestData.CreatePosting(securityId, date, type, amount, quantity);

    // Sets up two users with the same security: user A books a faulty buy, reverses it through the real
    // storno link shape and rebooks the correct quantity and price; user B only ever books the correct
    // quantity and price directly. Mirrors PortfolioAnalysisReportServiceTests_Reversals.
    private (Security SecurityA, User UserA, Security SecurityB, User UserB) SetupRebookingPair(DateTime bookingDate)
    {
        var userA = new User($"user-a-{Guid.NewGuid():N}", "hash");
        var userB = new User($"user-b-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(userA);
        _db.Users.Add(userB);

        var securityA = CreateSecurityFor(userA.Id, "Apple");
        var securityB = CreateSecurityFor(userB.Id, "Apple");

        var (faultyBuy, reversal) = SecurityReversalTestData.CreateLinkedPair(
            securityA.Id, bookingDate, SecurityPostingSubType.Buy, -500m, 50m, userA.Id);
        _db.Postings.Add(faultyBuy);
        _db.Postings.Add(reversal);

        _db.Postings.Add(Buy(securityA.Id, bookingDate, -600m, 60m));
        _db.Postings.Add(Buy(securityB.Id, bookingDate, -600m, 60m));

        // Both users' security gets the exact same price history, so every price-dependent metric (market
        // value, unrealized gain/loss, performance chart points) becomes a real, non-null number instead of
        // trivially comparing null against null, while staying numerically identical between A and B.
        var currentPriceDate = DateTime.UtcNow.Date;
        _db.SecurityPrices.Add(new SecurityPrice(securityA.Id, bookingDate, 12.00m));
        _db.SecurityPrices.Add(new SecurityPrice(securityA.Id, currentPriceDate, 15.00m));
        _db.SecurityPrices.Add(new SecurityPrice(securityB.Id, bookingDate, 12.00m));
        _db.SecurityPrices.Add(new SecurityPrice(securityB.Id, currentPriceDate, 15.00m));

        return (securityA, userA, securityB, userB);
    }

    /// <summary>Single-security equivalence of <see cref="ReturnAnalysisService.GetReturnSummaryAsync"/>.</summary>
    [Fact]
    public async Task GetReturnSummaryAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetReturnSummaryAsync(securityA.Id, userA.Id, ct);
        var resultB = await _sut.GetReturnSummaryAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equivalent(resultB, resultA, strict: true);
    }

    /// <summary>Single-security equivalence of <see cref="ReturnAnalysisService.GetDetailedMetricsAsync"/>.</summary>
    [Fact]
    public async Task GetDetailedMetricsAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetDetailedMetricsAsync(securityA.Id, userA.Id, ct);
        var resultB = await _sut.GetDetailedMetricsAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equivalent(resultB, resultA, strict: true);
    }

    /// <summary>Single-security equivalence of <see cref="ReturnAnalysisService.GetPeriodicReturnsAsync"/>.</summary>
    [Fact]
    public async Task GetPeriodicReturnsAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetPeriodicReturnsAsync(securityA.Id, userA.Id, ct);
        var resultB = await _sut.GetPeriodicReturnsAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equivalent(resultB, resultA, strict: true);
    }

    /// <summary>Single-security equivalence of <see cref="ReturnAnalysisService.GetCashflowTimelineAsync"/>.</summary>
    [Fact]
    public async Task GetCashflowTimelineAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetCashflowTimelineAsync(securityA.Id, userA.Id, ct);
        var resultB = await _sut.GetCashflowTimelineAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);

        // PostingId references the originating posting, which naturally differs between the two
        // independently booked users; every other field of each entry must still line up.
        var entriesA = resultA.Entries.Select(e => (e.Date, e.Type, e.Amount, e.Description)).ToList();
        var entriesB = resultB.Entries.Select(e => (e.Date, e.Type, e.Amount, e.Description)).ToList();
        Assert.Equivalent(entriesB, entriesA, strict: true);
        Assert.Equivalent(resultB.AnnualSummaries, resultA.AnnualSummaries, strict: true);
    }

    /// <summary>Single-security equivalence of the performance chart data (<see cref="ReturnAnalysisService.GetPerformanceChartDataAsync"/>).</summary>
    [Fact]
    public async Task GetPerformanceChartDataAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetPerformanceChartDataAsync(securityA.Id, userA.Id, ChartTimeRange.All, ct);
        var resultB = await _sut.GetPerformanceChartDataAsync(securityB.Id, userB.Id, ChartTimeRange.All, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equivalent(resultB, resultA, strict: true);
    }

    /// <summary>Single-security equivalence of <see cref="ReturnAnalysisService.GetKpiBreakdownsAsync"/>.</summary>
    [Fact]
    public async Task GetKpiBreakdownsAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked()
    {
        var ct = TestContext.Current.CancellationToken;
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);
        var (securityA, userA, securityB, userB) = SetupRebookingPair(bookingDate);
        await _db.SaveChangesAsync(ct);

        var resultA = await _sut.GetKpiBreakdownsAsync(securityA.Id, userA.Id, ct);
        var resultB = await _sut.GetKpiBreakdownsAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equivalent(resultB, resultA, strict: true);
    }

    // Sets up two users: user A has a dividend+tax group that was fully, consistently reversed in the
    // current year plus an active dividend+tax group also in the current year; user B only ever has the
    // active group. An anchor buy in a past year keeps both users' annual breakdown spanning back to that
    // year, so it still appears as a zero row instead of being absent from the comparison.
    private (Security SecurityA, User UserA, Security SecurityB, User UserB) SetupDividendReversalPair(
        DateTime anchorDate, DateTime currentDividendDate)
    {
        var userA = new User($"user-a-{Guid.NewGuid():N}", "hash");
        var userB = new User($"user-b-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(userA);
        _db.Users.Add(userB);

        var securityA = CreateSecurityFor(userA.Id, "DivCo");
        var securityB = CreateSecurityFor(userB.Id, "DivCo");

        _db.Postings.Add(Buy(securityA.Id, anchorDate, -600m, 60m));
        _db.Postings.Add(Buy(securityB.Id, anchorDate, -600m, 60m));

        // User A only: a fully consistent, eliminated dividend+tax reversal pair in the current year - not
        // the anchor year, so an unreversed group would wrongly inflate DividendYieldCurrentYear if the
        // reversal exclusion were broken; a reversed group in a different year could never do that, making
        // such a test pass even with broken exclusion logic.
        var (divOriginal, divReversal) = SecurityReversalTestData.CreateLinkedPair(
            securityA.Id, currentDividendDate, SecurityPostingSubType.Dividend, 150m, null, userA.Id);
        _db.Postings.Add(divOriginal);
        _db.Postings.Add(divReversal);

        var (taxOriginal, taxReversal) = SecurityReversalTestData.CreateLinkedPair(
            securityA.Id, currentDividendDate, SecurityPostingSubType.Tax, -30m, null, userA.Id);
        _db.Postings.Add(taxOriginal);
        _db.Postings.Add(taxReversal);

        // Both users: an active dividend+tax group this year.
        _db.Postings.Add(Simple(securityA.Id, currentDividendDate, SecurityPostingSubType.Dividend, 300m, null));
        _db.Postings.Add(Simple(securityA.Id, currentDividendDate, SecurityPostingSubType.Tax, -50m, null));
        _db.Postings.Add(Simple(securityB.Id, currentDividendDate, SecurityPostingSubType.Dividend, 300m, null));
        _db.Postings.Add(Simple(securityB.Id, currentDividendDate, SecurityPostingSubType.Tax, -50m, null));

        return (securityA, userA, securityB, userB);
    }

    /// <summary>
    /// The annual dividend breakdown (gross and net, via <c>BuildAnnualDividends</c>) reflects only the
    /// active dividend group; the fully reversed group, booked in the same year, neither appears nor skews
    /// the cumulative net total.
    /// </summary>
    [Fact]
    public async Task GetPeriodicReturnsAsync_ShouldKeepGrossAndNetDividends_WhenDividendGroupWasReversed()
    {
        var ct = TestContext.Current.CancellationToken;
        var anchorDate = new DateTime(DateTime.UtcNow.Year - 1, 6, 15);
        var currentDate = DateTime.UtcNow.Date;
        var (securityA, userA, securityB, userB) = SetupDividendReversalPair(anchorDate, currentDate);
        await _db.SaveChangesAsync(ct);

        var periodicA = await _sut.GetPeriodicReturnsAsync(securityA.Id, userA.Id, ct);
        var periodicB = await _sut.GetPeriodicReturnsAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(periodicA);
        Assert.NotNull(periodicB);
        Assert.Equivalent(periodicB.AnnualDividends, periodicA.AnnualDividends, strict: true);
    }

    /// <summary>
    /// The gross dividend yield for the current year (intentionally stays gross, not net of taxes) is
    /// unaffected by a dividend group that was fully reversed, also within the current year.
    /// </summary>
    [Fact]
    public async Task GetDetailedMetricsAsync_ShouldKeepDividendYield_WhenDividendGroupWasReversed()
    {
        var ct = TestContext.Current.CancellationToken;
        var anchorDate = new DateTime(DateTime.UtcNow.Year - 1, 6, 15);
        var currentDate = DateTime.UtcNow.Date;
        var (securityA, userA, securityB, userB) = SetupDividendReversalPair(anchorDate, currentDate);
        await _db.SaveChangesAsync(ct);

        var detailedA = await _sut.GetDetailedMetricsAsync(securityA.Id, userA.Id, ct);
        var detailedB = await _sut.GetDetailedMetricsAsync(securityB.Id, userB.Id, ct);

        Assert.NotNull(detailedA);
        Assert.NotNull(detailedB);
        Assert.Equal(detailedB.DividendYieldCurrentYear, detailedA.DividendYieldCurrentYear);
    }

    /// <summary>
    /// A one-sided reversal link (only the reversal points back at the original) leaves both postings
    /// effective and diagnoses the inconsistency. Their quantities cancel to a phantom position, so the
    /// canonical current share count is zero instead of the postings being silently excluded.
    /// </summary>
    [Fact]
    public async Task GetReturnSummaryAsync_ShouldKeepBothSidesEffective_WhenOnlyReversalIsLinked()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "OneSided");
        var bookingDate = DateTime.UtcNow.Date.AddMonths(-3);

        var (original, reversal) = SecurityReversalTestData.CreateOneSidedReversalLink(
            security.Id, bookingDate, SecurityPostingSubType.Buy, -600m, 60m);
        _db.Postings.Add(original);
        _db.Postings.Add(reversal);
        await _db.SaveChangesAsync(ct);

        var result = await _sut.GetReturnSummaryAsync(security.Id, user.Id, ct);

        Assert.NotNull(result);
        Assert.Equal(0m, result.TotalSharesHeld);
    }

    /// <summary>An unlinked negative reversal buy remains effective with its sign: the canonical share count is the signed net quantity, not the untrimmed FIFO lot sum.</summary>
    [Fact]
    public async Task GetReturnSummaryAsync_ShouldUseSignedNetQuantity_WhenUnlinkedNegativeBuyIsEffective()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "SignedNet");
        var bookingDate = DateTime.UtcNow.Date.AddMonths(-3);

        _db.Postings.Add(Buy(security.Id, bookingDate, -1_000m, 100m));
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, bookingDate.AddDays(1), 600m, 60m));
        await _db.SaveChangesAsync(ct);

        var result = await _sut.GetReturnSummaryAsync(security.Id, user.Id, ct);

        Assert.NotNull(result);
        Assert.Equal(40m, result.TotalSharesHeld);
    }

    /// <summary>A lone effective negative reversal buy remains visible as a negative position when no open FIFO lot triggers the phantom-position rule.</summary>
    [Fact]
    public async Task GetReturnSummaryAsync_ShouldPreserveNegativeQuantity_WhenNoOpenLotsExist()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "NegativeOnly");
        var bookingDate = DateTime.UtcNow.Date.AddMonths(-3);

        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, bookingDate, 600m, 60m));
        await _db.SaveChangesAsync(ct);

        var result = await _sut.GetReturnSummaryAsync(security.Id, user.Id, ct);

        Assert.NotNull(result);
        Assert.Equal(-60m, result.TotalSharesHeld);
    }

    /// <summary>
    /// A negative position without open FIFO lots is still an open position for the return series:
    /// the series extends to the current year, marks it as YTD and the negative terminal market value
    /// remains a signed IRR cashflow instead of being silently omitted.
    /// </summary>
    [Fact]
    public async Task GetPeriodicReturnsAndSummary_ShouldKeepNegativePositionVisible_WhenNoOpenLotsExist()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "NegativeSeries");
        var bookingDate = DateTime.UtcNow.Date.AddYears(-1);

        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, bookingDate, 600m, 60m));
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, bookingDate.AddDays(1), 5m));
        await _db.SaveChangesAsync(ct);

        var summary = await _sut.GetReturnSummaryAsync(security.Id, user.Id, ct);
        var periodic = await _sut.GetPeriodicReturnsAsync(security.Id, user.Id, ct);

        Assert.NotNull(summary);
        Assert.Equal(-60m, summary.TotalSharesHeld);
        Assert.Equal(-300m, summary.CurrentMarketValue);
        Assert.NotNull(summary.Irr);

        Assert.NotNull(periodic);
        var currentYearRow = Assert.Single(periodic.AnnualReturns, p => p.Year == DateTime.Today.Year);
        Assert.True(currentYearRow.IsYtd);
    }

    /// <summary>
    /// A negative net position is still an open position for the CAGR investment period: the period must
    /// end today and not at the last sell date. The scenario is constructed so that the period up to the
    /// last sell spans less than one year (which would yield no CAGR at all), while the period up to
    /// today spans more than one year — a non-null CAGR therefore proves the correct end date.
    /// </summary>
    [Fact]
    public async Task GetReturnSummaryAsync_ShouldExtendCagrPeriodToToday_WhenPositionIsNegative()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "NegativeCagr");
        var firstBuyDate = DateTime.UtcNow.Date.AddYears(-2);
        var sellDate = firstBuyDate.AddMonths(1);

        // Buy 100 shares, sell them one month later, then an unlinked negative reversal buy leaves a
        // negative net position of -60 without open FIFO lots. Net quantity: 100 - 100 - 60 = -60.
        _db.Postings.Add(Buy(security.Id, firstBuyDate, -1_000m, 100m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(security.Id, sellDate, SecurityPostingSubType.Sell, 1_200m, -100m));
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, sellDate.AddDays(1), 600m, 60m));
        _db.SecurityPrices.Add(new SecurityPrice(security.Id, DateTime.UtcNow.Date, 5m));
        await _db.SaveChangesAsync(ct);

        var result = await _sut.GetReturnSummaryAsync(security.Id, user.Id, ct);

        Assert.NotNull(result);
        Assert.Equal(-60m, result.TotalSharesHeld);
        // Less than one year passed between first buy and last sell; if the CAGR period incorrectly
        // ended at the last sell date (treating the negative position as fully sold), CAGR would be null.
        Assert.NotNull(result.Cagr);
    }

    /// <summary>
    /// The invested-capital KPI breakdown must label a negative net position as an open inconsistent
    /// position instead of "Position vollständig verkauft".
    /// </summary>
    [Fact]
    public async Task GetKpiBreakdownsAsync_ShouldUseNegativeInconsistentLabel_WhenPositionIsNegative()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        var security = CreateSecurityFor(user.Id, "NegativeBreakdown");
        var bookingDate = DateTime.UtcNow.Date.AddMonths(-3);

        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, bookingDate, 600m, 60m));
        await _db.SaveChangesAsync(ct);

        var result = await _sut.GetKpiBreakdownsAsync(security.Id, user.Id, ct);

        Assert.NotNull(result);
        var investedCapital = Assert.Single(result, k => k.KpiKey == "InvestedCapital");
        var group = Assert.Single(investedCapital.Groups);
        var item = Assert.Single(group.Items);
        Assert.Equal("Negative Position (Buchungsinkonsistenz) ohne verbleibende FIFO-Lots", item.Note);
    }

}
