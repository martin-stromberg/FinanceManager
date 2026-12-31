namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Shared cashflow and dividend primitives operating on the already reversal-resolved effective
/// transaction basis. Reused by both the single-security return analysis and the portfolio-level
/// analysis report so the two never drift apart on the definition of net trade flow, external cashflow
/// or net dividends.
/// </summary>
public static class SecurityCashflowHelper
{
    /// <summary>
    /// Net trade flow without fees: sum of absolute buy amounts minus the sum of sell amounts.
    /// Sell amounts are subtracted with their stored sign, so a negative sell amount (e.g. an
    /// unlinked sell reversal) increases the result. Matches the "Netto-Einzahlungen" tile definition.
    /// </summary>
    /// <param name="transactions">Transactions to sum.</param>
    /// <returns>Absolute buy amounts minus sell amounts (signed).</returns>
    public static decimal NetTradeFlow(IEnumerable<SecurityTransaction> transactions)
    {
        decimal flow = 0m;
        foreach (var t in transactions)
        {
            if (t.Type == SecurityPostingSubType.Buy) { flow += Math.Abs(t.Amount); }
            else if (t.Type == SecurityPostingSubType.Sell) { flow -= t.Amount; }
        }
        return flow;
    }

    /// <summary>
    /// External cashflow including fees as an additional outflow component: absolute buy and fee
    /// amounts count as capital committed. Sell amounts are subtracted with their stored sign, so a
    /// negative sell amount (e.g. an unlinked sell reversal) increases the result. Matches the
    /// Modified-Dietz cashflow definition.
    /// </summary>
    /// <param name="transactions">Transactions to sum.</param>
    /// <returns>Absolute buy and fee amounts minus sell amounts (signed).</returns>
    public static decimal ExternalCashflow(IEnumerable<SecurityTransaction> transactions)
    {
        decimal flow = 0m;
        foreach (var t in transactions)
        {
            if (t.Type == SecurityPostingSubType.Buy || t.Type == SecurityPostingSubType.Fee) { flow += Math.Abs(t.Amount); }
            else if (t.Type == SecurityPostingSubType.Sell) { flow -= t.Amount; }
        }
        return flow;
    }

    /// <summary>
    /// Net dividends for the given transactions: gross dividends minus all taxes, with no group
    /// association (taxes on sells reduce net dividends the same way they do in the depot development).
    /// </summary>
    /// <param name="transactions">Transactions to sum (typically pre-filtered to a single year).</param>
    /// <returns>Gross dividends minus the absolute sum of all taxes.</returns>
    public static decimal NetDividends(IEnumerable<SecurityTransaction> transactions)
    {
        decimal dividends = 0m;
        decimal taxes = 0m;
        foreach (var t in transactions)
        {
            if (t.Type == SecurityPostingSubType.Dividend) { dividends += t.Amount; }
            else if (t.Type == SecurityPostingSubType.Tax) { taxes += Math.Abs(t.Amount); }
        }
        return dividends - taxes;
    }
}
