using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering step 3/4: collecting unlinked
/// negative-quantity reversal buys and matching them to an earlier (on-or-before) exact-quantity buy.
/// </summary>
public sealed class SecurityReversalResolverTests_UnlinkedReversals
{
    /// <summary>A single unlinked reversal buy matches the one earlier buy with the exact opposite quantity; both are excluded, nothing remains active.</summary>
    [Fact]
    public void Resolve_ShouldMatchUniqueEarlierBuy_WhenOnlyOneCandidateExists()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalBuy = Posting(2, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy, reversalBuy]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>A new booking after a fully unlinked reversal remains active once the reversed buy is matched away.</summary>
    [Fact]
    public void Resolve_ShouldKeepRebooking_WhenEarlierBuyIsReversedAndRebooked()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalBuy = Posting(2, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);
        var rebooking = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -500m, 50m);

        var result = SecurityReversalResolver.Resolve([buy, reversalBuy, rebooking]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(3), active.Id);
        Assert.Equal(50m, active.Quantity);
        Assert.Equal(2, result.Inconsistencies.Count);
    }

    /// <summary>With two equally-dated candidates, the one whose amount is exactly opposite the reversal's amount is preferred.</summary>
    [Fact]
    public void Resolve_ShouldPreferExactAmountMatch_WhenMultipleCandidatesShareQuantity()
    {
        var wrongAmountBuy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -590m, 60m);
        var exactAmountBuy = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([wrongAmountBuy, exactAmountBuy, reversalBuy]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(1), active.Id);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2));
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(3));
    }

    /// <summary>With no amount match, the candidate whose date is nearest to the reversal date is preferred.</summary>
    [Fact]
    public void Resolve_ShouldPreferNearestDate_WhenNoCandidateMatchesAmountExactly()
    {
        var farBuy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -590m, 60m);
        var nearBuy = Posting(2, new DateTime(2025, 1, 8), SecurityPostingSubType.Buy, -591m, 60m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([farBuy, nearBuy, reversalBuy]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(1), active.Id);
    }

    /// <summary>An already-excluded CounterpartMissing buy (a new booking whose original is still marked storno) is matched before touching an otherwise active buy, so the rebooking is not mistakenly re-excluded.</summary>
    [Fact]
    public void Resolve_ShouldPreferAlreadyExcludedCounterpartMissingBuy_WhenOriginalIsStillMarkedAsReversed()
    {
        var markedOriginal = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(99));
        var unrelatedActiveBuy = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([markedOriginal, unrelatedActiveBuy, reversalBuy]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(2), active.Id);
    }

    /// <summary>Documents the known limitation of an exact-quantity rebooking dated on the reversal's own day: when a
    /// same-day exact-quantity buy exists alongside unrelated earlier buys of a different quantity, step 4
    /// matches the same-day buy (the <c>&lt;=</c> boundary in <c>DateMatches</c> includes same day), excluding
    /// it together with the reversal, while the earlier, non-matching buys stay active. This is the scenario the
    /// code review flagged: using <c>&lt;</c> instead of <c>&lt;=</c> in <c>DateMatches</c> would make the
    /// same-day buy ineligible in step 4, and the result below would differ.</summary>
    /// <remarks>Accepted limitation: the resolver reports 60 shares and invested capital 600, which is correct
    /// when the two 30-share buys are genuine. The data would instead represent 900 of invested capital only
    /// if the two 30-share buys were themselves the erroneous ones and the same-day 60-share buy was the real
    /// rebooking.</remarks>
    [Fact]
    public void Resolve_ShouldMatchSameDayBuy_WhenQuantityIsExact()
    {
        var earlierBuy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var earlierBuy2 = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);
        var sameDayBuy = Posting(4, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -900m, 60m);

        var result = SecurityReversalResolver.Resolve([earlierBuy1, earlierBuy2, reversalBuy, sameDayBuy]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal(60m, result.ActiveTransactions.Sum(t => t.Quantity ?? 0m));
        Assert.Equal(600m, result.ActiveTransactions.Sum(t => -t.Amount));
        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(4));
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Step 4 only matches a buy whose quantity exactly equals the reversal's needed quantity; two
    /// earlier buys that individually fall short are never combined, so the reversal quantity falls through to
    /// the control-balance walk (steps 5/6) instead.</summary>
    /// <param name="postings">The full posting sequence for one case.</param>
    /// <param name="expectedActiveId">Id seed of the single expected active transaction, or <c>null</c> when several remain active.</param>
    /// <param name="expectedCapital">Expected invested capital via the real <see cref="FifoCostBasisCalculator"/>.</param>
    /// <param name="sharesHeldCheckDate">Date to evaluate <see cref="SecurityValuationHelper.SharesHeldOnDate"/> at.</param>
    /// <param name="expectedSharesHeldOnCheckDate">Expected shares held on <paramref name="sharesHeldCheckDate"/>.</param>
    /// <param name="expectedRestCount">Expected number of postings in the resulting inconsistency rest.</param>
    /// <param name="expectedRealizedGains">Expected <see cref="FifoCostBasisResult.RealizedGains"/>, or <c>null</c> to skip that assertion.</param>
    [Theory]
    [MemberData(nameof(EarlierBuysCoverReversalCases))]
    public void Resolve_ShouldKeepLaterExactBuy_WhenEarlierBuysCoverReversal(
        SecurityPostingSnapshot[] postings,
        int? expectedActiveId,
        decimal expectedCapital,
        DateTime sharesHeldCheckDate,
        decimal expectedSharesHeldOnCheckDate,
        int expectedRestCount,
        decimal? expectedRealizedGains = null)
    {
        var result = SecurityReversalResolver.Resolve(postings);

        if (expectedActiveId is { } id)
        {
            var active = Assert.Single(result.ActiveTransactions);
            Assert.Equal(Id(id), active.Id);
        }

        var fifo = CalculateFifo(result);
        Assert.Equal(expectedCapital, fifo.TotalCostBasis, 10);
        Assert.Equal(expectedSharesHeldOnCheckDate, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, sharesHeldCheckDate));
        Assert.Equal(expectedRestCount, result.Inconsistencies.Count);

        if (expectedRealizedGains is { } realizedGains)
        {
            Assert.Equal(realizedGains, fifo.RealizedGains, 10);
        }
    }

    /// <summary>Theory data for <see cref="Resolve_ShouldKeepLaterExactBuy_WhenEarlierBuysCoverReversal"/>, taken verbatim from plan.md's worked examples.</summary>
    /// <returns>Theory rows.</returns>
    public static IEnumerable<object[]> EarlierBuysCoverReversalCases()
    {
        // (1) Two earlier buys of +30 each, an unlinked reversal of -60, and a later exact-match buy of +60
        // (after the reversal date): neither earlier buy alone equals the needed 60, so step 4 finds no match;
        // the control-balance walk then excludes both earlier buys on the reversal's own day, leaving only
        // the later buy.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -300m, 30m),
                Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m),
                Posting(4, new DateTime(2025, 1, 11), SecurityPostingSubType.Buy, -900m, 60m),
            },
            4,
            900m,
            new DateTime(2025, 1, 10),
            0m,
            3,
        };

        // (2) A buy of +60, an unlinked reversal of -10 (no exact match), a sell of 50, and a later buy of +10
        // (booked after the sell empties the control balance to 0 and consumes the open reversal quantity): the
        // first buy is trimmed to 50 by the control-balance walk; invested capital (open lots) comes only from
        // the later buy.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Sell, 550m, -50m),
                Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -150m, 10m),
            },
            null!,
            150m,
            new DateTime(2025, 1, 3),
            0m,
            2,
        };

        // (3) Same as (2), with a further sell of the remaining 10 shares for 160 afterward: both lots are
        // fully consumed, realized gain is 50 (first sell) + 10 (second sell) = 60.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Sell, 550m, -50m),
                Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -150m, 10m),
                Posting(6, new DateTime(2025, 1, 6), SecurityPostingSubType.Sell, 160m, -10m),
            },
            null!,
            0m,
            new DateTime(2025, 1, 6),
            0m,
            2,
            60m,
        };

        // (4) A buy of +10, an unlinked reversal of -10 (an exact match for the buy exists on/before the
        // reversal's date, so step 4 excludes that buy), and a later buy of +10 (untouched since the reversal
        // was already resolved).
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -150m, 10m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, -100m, 10m),
            },
            3,
            100m,
            new DateTime(2025, 1, 2),
            0m,
            2,
        };
    }

    /// <summary>Step 6 (later-buy rebooking) assigns a later exact-quantity buy to a reversal that stays open
    /// throughout the control-balance walk because the balance never drops to or below zero.</summary>
    /// <param name="postings">The full posting sequence for one case.</param>
    /// <param name="expectedTotalQuantity">Expected sum of active transaction quantities.</param>
    /// <param name="expectedCapital">Expected invested capital via the real <see cref="FifoCostBasisCalculator"/>.</param>
    /// <param name="sharesHeldCheckDate">Date to evaluate <see cref="SecurityValuationHelper.SharesHeldOnDate"/> at, or <c>null</c> to skip that assertion.</param>
    /// <param name="expectedSharesHeldOnCheckDate">Expected shares held on <paramref name="sharesHeldCheckDate"/>.</param>
    /// <param name="expectedRestCount">Expected number of postings in the resulting inconsistency rest.</param>
    [Theory]
    [MemberData(nameof(ReversalStaysOpenCases))]
    public void Resolve_ShouldMatchLaterExactBuy_WhenReversalStaysOpen(
        SecurityPostingSnapshot[] postings,
        decimal expectedTotalQuantity,
        decimal expectedCapital,
        DateTime? sharesHeldCheckDate,
        decimal? expectedSharesHeldOnCheckDate,
        int expectedRestCount)
    {
        var result = SecurityReversalResolver.Resolve(postings);

        Assert.Equal(expectedTotalQuantity, result.ActiveTransactions.Sum(t => t.Quantity ?? 0m));

        var fifo = CalculateFifo(result);
        Assert.Equal(expectedCapital, fifo.TotalCostBasis, 10);

        if (sharesHeldCheckDate is { } date)
        {
            Assert.Equal(expectedSharesHeldOnCheckDate, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, date));
        }

        Assert.Equal(expectedRestCount, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Theory data for <see cref="Resolve_ShouldMatchLaterExactBuy_WhenReversalStaysOpen"/>. Known-limitation
    /// values: case (1) truly holds 20 shares between the reversal and the later buy with invested capital 1,100
    /// (reported: 80 shares, capital 800); case (3) truly holds 50 shares in the interim with invested capital 650
    /// (reported: 60 shares, capital 600). Net deposits deviate the same way, because they are derived from the
    /// same reported buy/sell quantities and amounts.</summary>
    /// <returns>Theory rows.</returns>
    public static IEnumerable<object[]> ReversalStaysOpenCases()
    {
        // (1) Three same-day buys (30, 30, 20 = 80 total) keep the control balance positive (20) on the
        // reversal's own day, so step 5 never trims; step 6 then assigns the later exact +60 buy instead.
        // This duplicates the scenario already covered by
        // Resolve_ShouldMatchLaterExactBuy_WhenControlBalanceStaysPositiveOnReversalDate in
        // SecurityReversalResolverTests_ControlBalance (kept there for the plain control-balance assertions);
        // this theory case adds the SharesHeldOnDate assertion plan.md calls for.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m),
                Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m),
                Posting(3, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -200m, 20m),
                Posting(4, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m),
                Posting(5, new DateTime(2025, 1, 20), SecurityPostingSubType.Buy, -900m, 60m),
            },
            80m,
            800m,
            new DateTime(2025, 1, 15),
            80m,
            2,
        };

        // (2) No earlier buy at all: the reversal is the earliest posting, so step 4 finds nothing; the
        // control-balance walk never removes anything (no lots exist yet on the reversal's own day), and step 6
        // assigns the first same-day, exact-quantity buy, leaving the second (unrelated) buy active.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 600m, -60m),
                Posting(2, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -240m, 20m),
            },
            20m,
            240m,
            null!,
            null!,
            2,
        };

        // (3) A buy of +60 keeps the control balance positive throughout (never reaches the reversal's needed
        // 10), so step 6 assigns the later exact +10 buy instead of ever trimming the first buy.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -150m, 10m),
            },
            60m,
            600m,
            new DateTime(2025, 1, 2),
            60m,
            2,
        };
    }

    /// <summary>Step 4 can match a reversal to an earlier buy from which shares were already sold: the active
    /// basis then carries the still-untouched sibling buy plus the sell, and the real
    /// <see cref="FifoCostBasisCalculator"/> consumes exactly the matched buy's remaining quantity.</summary>
    [Fact]
    public void Resolve_ShouldCoverEarlierSellByRebooking_WhenRebookingHasOriginalDate()
    {
        var buy60 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var buy58 = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -580m, 58m);
        var sell = Posting(3, new DateTime(2025, 1, 2), SecurityPostingSubType.Sell, 240m, -20m);
        var reversalBuy = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy60, buy58, sell, reversalBuy]);

        var fifo = CalculateFifo(result);
        Assert.Equal(38m, fifo.TotalSharesHeld);
        Assert.Equal(38m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 10)));
        Assert.Equal(40m, fifo.RealizedGains, 10);
        Assert.False(fifo.HasOversellWarning);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Documents the known limitation of an earlier sell from a buy that is later excluded by a
    /// matched reversal: step 4 excludes the whole matched buy even though shares were already sold from it,
    /// so the sell can be left without lots. Accepted deviation: the data truly represents 38 shares held and
    /// invested capital 380; realized gains are truly 40 (case a) and 116 (case b) instead of the values
    /// asserted below.</summary>
    /// <param name="includeFinalSell">Whether a further sell of the remaining 38 shares is booked last.</param>
    /// <param name="expectedRealizedGains">Expected realized gains with the data as given.</param>
    /// <param name="expectedHasPhantomLots">Expected <see cref="FifoCostBasisResult.HasPhantomLots"/>.</param>
    [Theory]
    [InlineData(false, 240.0, false)]
    [InlineData(true, 316.0, true)]
    public void Resolve_ShouldExcludeMatchedBuyCompletely_WhenSellPrecedesReversalAndRebooking(
        bool includeFinalSell,
        double expectedRealizedGains,
        bool expectedHasPhantomLots)
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var sell = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Sell, 240m, -20m);
        var reversalBuy = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 600m, -60m);
        var rebooking = Posting(6, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -580m, 58m);

        var postings = new List<SecurityPostingSnapshot> { buy, sell, reversalBuy, rebooking };
        if (includeFinalSell)
        {
            postings.Add(Posting(7, new DateTime(2025, 1, 6), SecurityPostingSubType.Sell, 456m, -38m));
        }

        var result = SecurityReversalResolver.Resolve(postings);

        var fifo = CalculateFifo(result);

        if (includeFinalSell)
        {
            Assert.Equal(0m, fifo.TotalSharesHeld);
            Assert.Equal(0m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 10)));
        }
        else
        {
            Assert.Equal(58m, fifo.TotalSharesHeld);
            Assert.Equal(38m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 10)));
            Assert.Equal(580m, fifo.TotalCostBasis, 10);
            Assert.True(fifo.HasOversellWarning);
        }

        Assert.Equal((decimal)expectedRealizedGains, fifo.RealizedGains, 10);
        Assert.Equal(expectedHasPhantomLots, fifo.HasPhantomLots);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Regression for Issue #740 (A8): a reversal (B) carries both references at once — its
    /// <c>ReversalForPostingId</c> correctly points to the existing original A, while its unrelated
    /// <c>ReversedByPostingId</c> points to a missing posting. Step 2 excludes A and B correctly, but
    /// marks B's state as <see cref="SecurityDataInconsistencyKind.CounterpartMissing"/> (set first, via
    /// the missing <c>ReversedByPostingId</c> reference). Step 3 must not collect B into the unlinked-
    /// reversal pool just because that state happens to be <c>CounterpartMissing</c>: B's actual
    /// <c>ReversalForPostingId</c> target (A) does exist, so an unrelated active buy (C) with the same
    /// quantity must stay untouched instead of being wrongly consumed as B's phantom match.</summary>
    [Fact]
    public void Resolve_ShouldLeaveUnrelatedBuyActive_WhenReversalHasExistingOriginalButMissingReversedByTarget()
    {
        var originalA = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var unrelatedC = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalB = Posting(
            3,
            new DateTime(2025, 1, 10),
            SecurityPostingSubType.Buy,
            600m,
            -60m,
            reversalForPostingId: Id(1),
            reversedByPostingId: Id(99));

        var result = SecurityReversalResolver.Resolve([originalA, unrelatedC, reversalB]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(2), active.Id);
        Assert.Equal(60m, active.Quantity);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(1) && i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(3) && i.Kind == SecurityDataInconsistencyKind.CounterpartMissing);
    }

    /// <summary>Regression for Issue #740 (A8): a reversal (B) whose original is truly missing, but whose
    /// unrelated <c>ReversedByPostingId</c> points to an existing posting (X) that does not link back to
    /// it. Step 2 then excludes B as <see cref="SecurityDataInconsistencyKind.CounterpartNotLinkedBack"/>
    /// (set first, via the existing but non-reciprocal <c>ReversedByPostingId</c> target) rather than
    /// <c>CounterpartMissing</c>. Step 3 must still collect B into the unlinked-reversal pool, because its
    /// <c>ReversalForPostingId</c> genuinely references nothing: an unrelated, otherwise-active buy (D)
    /// with the matching quantity must be recognized as B's phantom match and excluded, instead of being
    /// left active.</summary>
    [Fact]
    public void Resolve_ShouldExcludeMatchingUnrelatedBuy_WhenReversalOriginalIsMissingButReversedByTargetExistsWithoutLinkback()
    {
        var unrelatedX = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null);
        var phantomMatchD = Posting(2, new DateTime(2024, 12, 31), SecurityPostingSubType.Buy, -100m, 10m);
        var reversalB = Posting(
            3,
            new DateTime(2025, 1, 10),
            SecurityPostingSubType.Buy,
            100m,
            -10m,
            reversalForPostingId: Id(999),
            reversedByPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([unrelatedX, phantomMatchD, reversalB]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(1) && i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(3) && i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.CounterpartMissing);
    }
}
