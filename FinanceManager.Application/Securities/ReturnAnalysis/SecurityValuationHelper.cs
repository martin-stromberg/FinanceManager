namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Shared valuation primitives operating on a single security's transaction and price history.
/// Reused by the security position API, the single-security return analysis and the portfolio-level
/// analysis report, so these chains never drift apart on the same underlying calculation.
/// </summary>
public static class SecurityValuationHelper
{
    /// <summary>
    /// Computes the displayed share count on or before a given date from already reversal-resolved
    /// transactions. Buy quantities contribute with their sign and sell quantities reduce the result
    /// by their absolute value. A negative net result is preserved as a booking inconsistency. If
    /// positive FIFO lots remain open although the net quantity is zero or negative, the inconsistent
    /// phantom position is displayed as zero.
    /// </summary>
    /// <param name="transactions">Transactions for a single security; they do not need to be pre-sorted.</param>
    /// <param name="date">Reference date (inclusive).</param>
    /// <returns>The signed or phantom-corrected shares held on the given date.</returns>
    public static decimal SharesHeldOnDate(IReadOnlyList<SecurityTransaction> transactions, DateTime date)
    {
        return CalculatePositionQuantityState(transactions, date).DisplayedQuantity;
    }

    /// <summary>
    /// Computes the current displayed position quantity using the same signed and phantom-position
    /// semantics as the date-based calculation.
    /// </summary>
    /// <param name="transactions">Already reversal-resolved transactions for a single security.</param>
    /// <returns>The signed or phantom-corrected current position quantity.</returns>
    public static decimal PositionQuantity(IReadOnlyList<SecurityTransaction> transactions)
    {
        return CalculatePositionQuantityState(transactions, DateTime.MaxValue).DisplayedQuantity;
    }

    private readonly record struct PositionQuantityState(decimal DisplayedQuantity, bool IsPhantomPosition);

    private static PositionQuantityState CalculatePositionQuantityState(IReadOnlyList<SecurityTransaction> transactions, DateTime asOfDate)
    {
        var cutoffDate = asOfDate.Date;
        var relevantTransactions = transactions
            .Where(t => t.Date.Date <= cutoffDate)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Type)
            .ThenBy(t => t.Id)
            .ToList();

        decimal netQuantity = 0m;
        foreach (var transaction in relevantTransactions)
        {
            if (transaction.Type == SecurityPostingSubType.Buy && transaction.Quantity is decimal buyQuantity)
            {
                netQuantity += buyQuantity;
            }
            else if (transaction.Type == SecurityPostingSubType.Sell && transaction.Quantity is decimal sellQuantity)
            {
                netQuantity -= Math.Abs(sellQuantity);
            }
        }

        var openPositiveLotQuantity = CalculateOpenPositiveLotQuantity(relevantTransactions);
        var isPhantomPosition = openPositiveLotQuantity > 0m && netQuantity <= 0m;
        return new PositionQuantityState(isPhantomPosition ? 0m : netQuantity, isPhantomPosition);
    }

    /// <summary>
    /// Replays positive buy lots in FIFO order and consumes them with the absolute quantities of sells.
    /// Only positive open lots are relevant for phantom detection; missing or negative quantities are
    /// deliberately retained only in the signed net quantity and are never normalized.
    /// </summary>
    /// <param name="transactions">The effective transactions of the security in chronological order.</param>
    /// <returns>The summed quantity of positive buy lots that remain open after FIFO consumption.</returns>
    private static decimal CalculateOpenPositiveLotQuantity(IEnumerable<SecurityTransaction> transactions)
    {
        var lots = new LinkedList<decimal>();

        foreach (var transaction in transactions)
        {
            if (transaction.Type == SecurityPostingSubType.Buy)
            {
                if (transaction.Quantity is decimal quantity && quantity > 0m)
                {
                    lots.AddLast(quantity);
                }

                continue;
            }

            if (transaction.Type != SecurityPostingSubType.Sell || transaction.Quantity is not decimal sellQuantity)
            {
                continue;
            }

            var remaining = Math.Abs(sellQuantity);
            while (remaining > 0m && lots.First is not null)
            {
                var first = lots.First;
                var consumed = Math.Min(first.Value, remaining);
                var rest = first.Value - consumed;
                remaining -= consumed;

                if (rest <= 0m)
                {
                    lots.RemoveFirst();
                }
                else
                {
                    first.Value = rest;
                }
            }
        }

        return lots.Sum();
    }

    /// <summary>
    /// Returns the latest known close price on or before <paramref name="date"/>. Prices must be sorted ascending by date.
    /// </summary>
    /// <param name="prices">Price history for a single security, sorted ascending by date.</param>
    /// <param name="date">Reference date (inclusive).</param>
    /// <returns>The latest close price on or before <paramref name="date"/>, or <c>0</c> when no price exists yet.</returns>
    public static decimal LatestPriceOnOrBefore(IReadOnlyList<(DateTime Date, decimal Close)> prices, DateTime date)
    {
        decimal price = 0m;
        foreach (var pr in prices)
        {
            if (pr.Date.Date > date.Date) { break; }
            price = pr.Close;
        }
        return price;
    }
}
