using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering steps 5 and 6 (the running
/// control-balance walk and iterative later-buy rebooking).
/// </summary>
public sealed class SecurityReversalResolverTests_ControlBalance
{
    /// <summary>+60 buy, −10 unlinked reversal, a sell of 50 → the buy is trimmed to +50, the sell stands, holdings end at 0; the open reversal quantity is fully charged against the trimmed buy.</summary>
    [Fact]
    public void Resolve_ShouldTrimBuyToSoldQuantity_WhenLaterSellEmptiesControlBalance()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var reversalBuy = Posting(2, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 100m, -10m);
        var sell = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Sell, 550m, -50m);

        var result = SecurityReversalResolver.Resolve([buy, reversalBuy, sell]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        var trimmedBuy = result.ActiveTransactions.Single(t => t.Id == Id(1));
        Assert.Equal(50m, trimmedBuy.Quantity);
        Assert.Equal(-500m, trimmedBuy.Amount);
        Assert.Equal(group, trimmedBuy.GroupId);
        var activeSell = result.ActiveTransactions.Single(t => t.Id == Id(3));
        Assert.Equal(-50m, activeSell.Quantity);
        Assert.Equal(0m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 15)));
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>+60 buy, +10 buy, a sell of 20, −50 unlinked reversal, then a later +30 buy → first buy is trimmed
    /// to the sold 20 shares, the second buy is fully excluded, sell and the later buy stand; holdings end at 30.
    /// With the real <see cref="FifoCostBasisCalculator"/>, the realized gain from the trimmed 20-share lot is 40.</summary>
    [Fact]
    public void Resolve_ShouldKeepSoldQuantityWithCost_WhenSellPrecedesUnlinkedReversal()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var buy2 = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -100m, 10m);
        var sell = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Sell, 240m, -20m);
        var reversalBuy = Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, 500m, -50m);
        var buy3 = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -330m, 30m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, sell, reversalBuy, buy3]);

        var trimmedBuy1 = result.ActiveTransactions.Single(t => t.Id == Id(1));
        Assert.Equal(20m, trimmedBuy1.Quantity);
        // Amount is proportionally trimmed without rounding to cents (plan: "ohne Rundung auf Cent").
        Assert.Equal(-200m, trimmedBuy1.Amount, 10);
        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(2));
        Assert.Contains(result.ActiveTransactions, t => t.Id == Id(3));
        Assert.Contains(result.ActiveTransactions, t => t.Id == Id(5));
        Assert.Equal(3, result.ActiveTransactions.Count);

        var fifo = CalculateFifo(result);
        Assert.Equal(30m, fifo.TotalSharesHeld);
        Assert.False(fifo.HasOversellWarning);
        Assert.Equal(40m, fifo.RealizedGains, 10);

        var inconsistencies = result.Inconsistencies;
        Assert.Equal(3, inconsistencies.Count);
        Assert.All(inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Steps 4 and 5 together: one reversal is matched to an earlier exact-quantity buy in step 4, a
    /// second, smaller reversal stays open and is trimmed away via the control-balance walk in step 5 (step 6
    /// finds no later buy to rebook). A first buy of +60, a second buy of +30, an unlinked reversal of -60
    /// (matched in step 4 against the first buy), a second unlinked reversal of -10 (trimmed from the second
    /// buy in step 5), and a sell of 20.</summary>
    [Fact]
    public void Resolve_ShouldTrimRemainingBuy_WhenMatchedAndOpenReversalsAreMixed()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var buy2 = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -300m, 30m);
        var reversal1 = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 600m, -60m);
        var reversal2 = Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, 100m, -10m);
        var sell = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Sell, 260m, -20m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, reversal1, reversal2, sell]);

        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(1));
        var trimmedBuy2 = result.ActiveTransactions.Single(t => t.Id == Id(2));
        Assert.Equal(20m, trimmedBuy2.Quantity);
        Assert.Equal(-200m, trimmedBuy2.Amount, 10);
        Assert.Contains(result.ActiveTransactions, t => t.Id == Id(5));
        Assert.Equal(2, result.ActiveTransactions.Count);

        var fifo = CalculateFifo(result);
        Assert.Equal(0m, fifo.TotalSharesHeld);
        Assert.Equal(0m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 10)));
        Assert.False(fifo.HasOversellWarning);
        Assert.Equal(60m, fifo.RealizedGains, 10);

        Assert.Equal(4, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>A storno dated before any buys ("−60, danach +30 und +30") is fully absorbed by the later buys themselves within the step 5 walk: no active transaction remains.</summary>
    [Fact]
    public void Resolve_ShouldExcludeLaterBuys_WhenUnlinkedReversalPrecedesThem()
    {
        var reversalBuy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 600m, -60m);
        var buy1 = Posting(2, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -300m, 30m);
        var buy2 = Posting(3, new DateTime(2025, 1, 20), SecurityPostingSubType.Buy, -300m, 30m);

        var result = SecurityReversalResolver.Resolve([reversalBuy, buy1, buy2]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>"+30, +30, −60, danach +20": the reversal is fully consumed by the two prior +30 buys once their own day is checked, leaving only the later +20 buy active.</summary>
    [Fact]
    public void Resolve_ShouldKeepLaterBuy_WhenReversalQuantityIsUsedUp()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var buy2 = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);
        var buy3 = Posting(4, new DateTime(2025, 1, 20), SecurityPostingSubType.Buy, -200m, 20m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, reversalBuy, buy3]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(4), active.Id);
        Assert.Equal(20m, active.Quantity);
    }

    /// <summary>Three same-day buys of +30, +30 and +20, an unlinked reversal of -60, and a later buy of +60: the control balance stays positive on the reversal's own day (20 &gt; 0), so step 6 assigns the later exact match and excludes it, leaving the three original buys active — the documented "later buy while reversal quantity stays open" limitation.</summary>
    [Fact]
    public void Resolve_ShouldMatchLaterExactBuy_WhenControlBalanceStaysPositiveOnReversalDate()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var buy2 = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var buy3 = Posting(3, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -200m, 20m);
        var reversalBuy = Posting(4, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);
        var laterBuy = Posting(5, new DateTime(2025, 1, 20), SecurityPostingSubType.Buy, -900m, 60m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, buy3, reversalBuy, laterBuy]);

        Assert.Equal(3, result.ActiveTransactions.Count);
        Assert.Equal(80m, result.ActiveTransactions.Sum(t => t.Quantity ?? 0m));
        Assert.Equal(800m, result.ActiveTransactions.Sum(t => -t.Amount));
        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(5));
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>A buy (or part of it) that was never sold from, and that the reversal fully consumes, is excluded
    /// rather than trimmed to zero. Uses two buys that together match the reversal's quantity so step 4 (which
    /// only matches a single buy of exactly the needed quantity) cannot resolve it, forcing the control-balance
    /// walk (step 5) to be the one excluding all three postings.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBuyEntirely_WhenNothingWasSoldAndNothingRemains()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m);
        var buy2 = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -300m, 30m);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, reversalBuy]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>A fee linked (via GroupId) to a buy that step 5 trims stays active in full: trimming is not a group-completeness exclusion.</summary>
    [Fact]
    public void Resolve_ShouldKeepFeeInFull_WhenBuyIsTrimmed()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 100m, -10m);
        var sell = Posting(4, new DateTime(2025, 1, 10), SecurityPostingSubType.Sell, 550m, -50m);

        var result = SecurityReversalResolver.Resolve([buy, fee, reversalBuy, sell]);

        var activeFee = result.ActiveTransactions.Single(t => t.Id == Id(2));
        Assert.Equal(-5m, activeFee.Amount);
        Assert.DoesNotContain(result.Inconsistencies, i => i.PostingId == Id(2));
    }

    /// <summary>Several open reversals are each matched to exactly one later buy via step 6, which restarts
    /// step 5 once per match. A buy of +50, two unlinked reversals of -10 and -20 (neither finds an exact match),
    /// and two later buys of +10 and +20 (the later exact matches for the two reversals respectively).
    /// Known-limitation values (a later buy booked while a reversal quantity stays open): the data truly
    /// represents invested capital 580 and 40/20/30 shares held after the respective postings (reported: capital
    /// 500, 50 shares throughout). Net deposits deviate
    /// the same way, because they are derived from the same reported buy/sell quantities and amounts.</summary>
    [Fact]
    public void Resolve_ShouldMatchEachReversalOnce_WhenSeveralReversalsStayOpen()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -500m, 50m);
        var reversal1 = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m);
        var reversal2 = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 200m, -20m);
        var laterBuy1 = Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, -120m, 10m);
        var laterBuy2 = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -260m, 20m);

        var result = SecurityReversalResolver.Resolve([buy, reversal1, reversal2, laterBuy1, laterBuy2]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(1), active.Id);
        Assert.Equal(50m, active.Quantity);

        var fifo = CalculateFifo(result);
        Assert.Equal(500m, fifo.TotalCostBasis, 10);

        Assert.Equal(50m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 2)));
        Assert.Equal(50m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 3)));
        Assert.Equal(50m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 4)));

        Assert.Equal(4, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, i.Kind));
    }

    /// <summary>Holds the known-limitation restriction of a stale holding in the interim after later assignment:
    /// a reversal only partially consumed in step 5 and then matched in step 6 leaves a technically expected gap.
    /// A buy of +10, a buy of +20, an unlinked reversal of -30, a buy of +30 and a further unlinked reversal of
    /// -10. Only the second buy (+20) ends up active. Known deviation: the holding after the third posting is
    /// truly 0 (reported: 20),
    /// and invested capital is truly 240 (reported: 200).</summary>
    [Fact]
    public void Resolve_ShouldKeepCurrentHolding_WhenPartlyOffsetReversalMatchesLaterBuy()
    {
        var buy1 = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -100m, 10m);
        var buy2 = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -200m, 20m);
        var reversal1 = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 300m, -30m);
        var buy3 = Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, -360m, 30m);
        var reversal2 = Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 100m, -10m);

        var result = SecurityReversalResolver.Resolve([buy1, buy2, reversal1, buy3, reversal2]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(2), active.Id);
        Assert.Equal(20m, active.Quantity);
        Assert.Equal(20m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 10)));
        Assert.Equal(20m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 3)));

        var fifo = CalculateFifo(result);
        Assert.Equal(200m, fifo.TotalCostBasis, 10);

        Assert.Equal(4, result.Inconsistencies.Count);
    }

    /// <summary>A sell with no fully covering earlier buy (an oversell with no lot to consume at all) must still
    /// reduce the control balance by its full quantity; capping the removal by the buy-minus-sell total in
    /// addition to the open reversal quantity left too few units trimmed. Each row: a sell, a buy, an unlinked
    /// reversal buy and a later, unrelated buy, in that order. Expected totals reflect the real, chronological
    /// <see cref="FifoCostBasisCalculator"/>: the oversell happens before any lot exists and therefore never
    /// reduces a lot created afterwards, so the later buy's full quantity remains on top of the trimmed buy.</summary>
    /// <param name="sellQuantity">Quantity of the first (oversold) sell.</param>
    /// <param name="buyQuantity">Quantity of the buy that follows the sell.</param>
    /// <param name="reversalQuantity">Negative quantity of the unlinked reversal buy.</param>
    /// <param name="laterBuyQuantity">Quantity of the buy booked after the reversal.</param>
    /// <param name="expectedFinalTotalSharesHeld">Expected <see cref="FifoCostBasisResult.TotalSharesHeld"/>.</param>
    [Theory]
    [InlineData(10, 20, -15, 10, 15)]
    [InlineData(10, 10, -8, 20, 22)]
    [InlineData(10, 12, -5, 10, 17)]
    public void Resolve_ShouldRemoveExactlyTheOpenReversalQuantity_WhenASellLeavesNoCoveringLot(
        decimal sellQuantity, decimal buyQuantity, decimal reversalQuantity, decimal laterBuyQuantity, decimal expectedFinalTotalSharesHeld)
    {
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, sellQuantity * 10m, -sellQuantity);
        var buy = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -buyQuantity * 10m, buyQuantity);
        var reversal = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, -reversalQuantity * 10m, reversalQuantity);
        var laterBuy = Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, -laterBuyQuantity * 10m, laterBuyQuantity);

        var result = SecurityReversalResolver.Resolve([sell, buy, reversal, laterBuy]);

        var fifo = CalculateFifo(result);
        Assert.Equal(expectedFinalTotalSharesHeld, fifo.TotalSharesHeld);
    }

    /// <summary>Holds the known limitation of an unlinked reversal buy with no matching purchase while the
    /// control balance stays positive: the buy is never trimmed because the control balance stays positive throughout,
    /// so only the reversal itself ends up in the rest. Accepted deviation: the reported holding is 60 shares,
    /// truly 50; with the additional sell, the reported holding after the sell is 30 shares, truly 20.</summary>
    /// <param name="includeSell">Whether an additional sell is booked after the reversal.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_ShouldKeepBuyUntrimmed_WhenControlBalanceStaysPositive(bool includeSell)
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m);

        var postings = new List<SecurityPostingSnapshot> { buy, reversal };
        if (includeSell)
        {
            postings.Add(Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Sell, 330m, -30m));
        }

        var result = SecurityReversalResolver.Resolve(postings);

        var activeBuy = result.ActiveTransactions.Single(t => t.Id == Id(1));
        Assert.Equal(60m, activeBuy.Quantity);
        Assert.Equal(-600m, activeBuy.Amount);
        if (includeSell)
        {
            Assert.Contains(result.ActiveTransactions, t => t.Id == Id(3));
            Assert.Equal(2, result.ActiveTransactions.Count);
        }
        else
        {
            Assert.Single(result.ActiveTransactions);
        }

        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(Id(2), inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, inconsistency.Kind);
    }

    /// <summary>Holds the assurance from step 5: on every day where the control balance (active buys minus active
    /// sells minus the open reversal quantity, computed on the sequence remaining after steps 4 and 6) is not
    /// positive, both the real <see cref="FifoCostBasisCalculator"/> and <see cref="SecurityValuationHelper.SharesHeldOnDate"/>
    /// must show no holding. This covers the original defect where a sell with no available lot at all
    /// (an oversell) was not reflected in the control balance.</summary>
    /// <param name="postings">The full posting sequence for one case.</param>
    /// <param name="checkDates">Every date on which the control balance is not positive; holdings must be zero on each.</param>
    /// <param name="expectedFinalTotalSharesHeld">Expected final <see cref="FifoCostBasisResult.TotalSharesHeld"/>.</param>
    [Theory]
    [MemberData(nameof(ControlBalanceNotPositiveCases))]
    public void Resolve_ShouldLeaveNoHolding_WhenControlBalanceIsNotPositive(
        SecurityPostingSnapshot[] postings,
        DateTime[] checkDates,
        decimal expectedFinalTotalSharesHeld)
    {
        var result = SecurityReversalResolver.Resolve(postings);

        foreach (var checkDate in checkDates)
        {
            Assert.Equal(0m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, checkDate));
        }

        var fifo = CalculateFifo(result);
        Assert.Equal(expectedFinalTotalSharesHeld, fifo.TotalSharesHeld);
    }

    /// <summary>Theory data for <see cref="Resolve_ShouldLeaveNoHolding_WhenControlBalanceIsNotPositive"/>.</summary>
    /// <returns>Theory rows.</returns>
    public static IEnumerable<object[]> ControlBalanceNotPositiveCases()
    {
        // (a) The original A1 repro: a sell with no available lot at all (dated before any buy) must still
        // reduce the control balance, even though the FIFO walk has no lot to trim for it.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 100m, -10m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -200m, 20m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 150m, -15m),
            },
            new[] { new DateTime(2025, 1, 10) },
            0m,
        };

        // (b) Same pattern with different magnitudes, confirming the formula generalizes.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 100m, -10m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -120m, 12m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 50m, -5m),
            },
            new[] { new DateTime(2025, 1, 10) },
            0m,
        };

        // (c) Two unlinked reversals with different dates: the open reversal quantity accumulates across both
        // dates, and the control balance only drops to or below zero once the second reversal's date is reached.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -300m, 30m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 250m, -25m),
            },
            new[] { new DateTime(2025, 1, 10) },
            0m,
        };

        // (d) A reversal that started as a linked reversal whose original posting does not exist
        // (CounterpartMissing) feeds into the same control-balance pool as any other unlinked reversal.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -200m, 20m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 250m, -25m, reversalForPostingId: Id(99)),
            },
            new[] { new DateTime(2025, 1, 10) },
            0m,
        };

        // (e) The step-6 later-buy rebooking case: step 5 already drops the control balance to -5 on the second
        // posting's date and removes the first buy's 20 shares there; the reversal booked on the fourth posting's
        // date stays open afterwards and is only resolved by step 6's later-buy match against the fifth posting.
        // The check date (the second posting) is the day step 5 already empties the holding to zero.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -200m, 20m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 250m, -25m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, -1000m, 100m),
                Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, 600m, -60m),
                Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -660m, 60m),
            },
            new[] { new DateTime(2025, 1, 2) },
            100m,
        };

        // (f) +60 buy, -10 unlinked reversal buy, then a sell of 50: the control balance only drops to zero
        // on the sell's own date (the reversal's 10 shares plus the sell's 50 shares exactly exhaust the 60
        // bought shares), trimming the buy down to the 50 shares the sell actually consumed.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(2, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, 100m, -10m),
                Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Sell, 550m, -50m),
            },
            new[] { new DateTime(2025, 1, 10) },
            0m,
        };

        // (g) +60 buy, +10 buy, a sell of 20, then a -50 unlinked reversal buy, then a later +30 buy: the
        // control balance only drops to zero on the reversal's own date (60 + 10 bought minus 20 sold minus
        // 50 reversed = 0), excluding the second buy entirely and trimming the first buy to the 20 shares the
        // sell consumed. Holdings stay at zero on both the sell's and the reversal's date, since nothing active
        // changes between them.
        yield return new object[]
        {
            new[]
            {
                Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m),
                Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -100m, 10m),
                Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Sell, 240m, -20m),
                Posting(4, new DateTime(2025, 1, 4), SecurityPostingSubType.Buy, 500m, -50m),
                Posting(5, new DateTime(2025, 1, 5), SecurityPostingSubType.Buy, -330m, 30m),
            },
            new[] { new DateTime(2025, 1, 3), new DateTime(2025, 1, 4) },
            30m,
        };
    }

    /// <summary>A pure oversell (no reversal involved), dated before any buy, must not make the oversold-
    /// shortfall tracking (introduced for the control-balance fix) double-count against an unrelated, later
    /// reversal: Sell 10 (no covering lot), Buy 30, unlinked reversal Buy −5. The control balance is positive
    /// from the second posting onward, so neither step 5 nor step 6 ever trims or excludes the buy; only the
    /// reversal itself is reported as a rest. Accepted deviation: <see cref="SecurityValuationHelper.SharesHeldOnDate"/>
    /// reports 20 shares (buy minus the unrelated oversell) and <see cref="FifoCostBasisResult.TotalSharesHeld"/>
    /// reports 30 (the oversell left no lot to reduce); neither matches the naive net quantity of 15.</summary>
    [Fact]
    public void Resolve_ShouldLeaveBuyUntouched_WhenAnUnrelatedEarlierOversellPrecedesAnOpenReversal()
    {
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 100m, -10m);
        var buy = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -300m, 30m);
        var reversal = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 50m, -5m);

        var result = SecurityReversalResolver.Resolve([sell, buy, reversal]);

        Assert.Equal(20m, SecurityValuationHelper.SharesHeldOnDate(result.ActiveTransactions, new DateTime(2025, 1, 3)));

        var fifo = CalculateFifo(result);
        Assert.Equal(30m, fifo.TotalSharesHeld);

        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(Id(3), inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, inconsistency.Kind);
    }
}
