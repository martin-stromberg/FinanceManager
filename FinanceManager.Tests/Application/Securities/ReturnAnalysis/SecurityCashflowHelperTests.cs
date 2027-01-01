using FinanceManager.Application.Securities.ReturnAnalysis;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityCashflowHelper"/> covering the shared cashflow and net-dividend
/// definitions reused by both the single-security return analysis and the portfolio analysis report.
/// </summary>
public sealed class SecurityCashflowHelperTests
{
    private static SecurityTransaction Tx(int idSeed, DateTime date, SecurityPostingSubType type, decimal amount, decimal? quantity)
        => new(Id(idSeed), date, type, amount, quantity, Guid.Empty);

    /// <summary>Net trade flow subtracts sell proceeds from buy outflows, ignoring fees.</summary>
    [Fact]
    public void NetTradeFlow_ShouldSubtractSales_WhenBuysAndSellsExist()
    {
        var buy = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var sell = Tx(2, new DateTime(2025, 2, 1), SecurityPostingSubType.Sell, 250m, -25m);
        var fee = Tx(3, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null);

        decimal result = SecurityCashflowHelper.NetTradeFlow([buy, sell, fee]);

        Assert.Equal(350m, result);
    }

    /// <summary>A negative sell amount is subtracted with its own stored sign, so it increases the net trade
    /// flow instead of reducing it (e.g. an unlinked sell reversal kept as its own transaction).</summary>
    [Fact]
    public void NetTradeFlow_ShouldIncreaseFlow_WhenSellAmountIsNegative()
    {
        var buy = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var sell = Tx(2, new DateTime(2025, 2, 1), SecurityPostingSubType.Sell, -250m, 25m);

        decimal result = SecurityCashflowHelper.NetTradeFlow([buy, sell]);

        Assert.Equal(850m, result);
    }

    /// <summary>External cashflow adds fees as capital committed, on top of buys minus sells.</summary>
    [Fact]
    public void ExternalCashflow_ShouldIncludeFees_WhenFeesExist()
    {
        var buy = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var fee = Tx(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null);
        var sell = Tx(3, new DateTime(2025, 2, 1), SecurityPostingSubType.Sell, 250m, -25m);

        decimal result = SecurityCashflowHelper.ExternalCashflow([buy, fee, sell]);

        Assert.Equal(355m, result);
    }

    /// <summary>A negative sell amount is subtracted with its own stored sign, so it increases external
    /// cashflow too (e.g. an unlinked sell reversal kept as its own transaction).</summary>
    [Fact]
    public void ExternalCashflow_ShouldIncreaseFlow_WhenSellAmountIsNegative()
    {
        var buy = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var fee = Tx(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null);
        var sell = Tx(3, new DateTime(2025, 2, 1), SecurityPostingSubType.Sell, -250m, 25m);

        decimal result = SecurityCashflowHelper.ExternalCashflow([buy, fee, sell]);

        Assert.Equal(855m, result);
    }

    /// <summary>External cashflow ignores dividends and taxes entirely.</summary>
    [Fact]
    public void ExternalCashflow_ShouldIgnoreDividendsAndTaxes_WhenPresent()
    {
        var dividend = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Dividend, 42m, null);
        var tax = Tx(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Tax, -10m, null);

        decimal result = SecurityCashflowHelper.ExternalCashflow([dividend, tax]);

        Assert.Equal(0m, result);
    }

    /// <summary>Net dividends subtract all taxes, regardless of whether the stored tax amount is negative or positive.</summary>
    [Fact]
    public void NetDividends_ShouldSubtractAllTaxes_WhenTaxSignsDiffer()
    {
        var dividend = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Dividend, 100m, null);
        var negativeTax = Tx(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Tax, -20m, null);
        var positiveTax = Tx(3, new DateTime(2025, 1, 2), SecurityPostingSubType.Tax, 5m, null);

        decimal result = SecurityCashflowHelper.NetDividends([dividend, negativeTax, positiveTax]);

        Assert.Equal(75m, result);
    }

    /// <summary>Net dividends subtract taxes on sells too, since there is no group association (Issue #740, confirmed decision).</summary>
    [Fact]
    public void NetDividends_ShouldSubtractTaxOnSell_WhenNoGroupAssociationExists()
    {
        var dividend = Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Dividend, 100m, null);
        var taxOnSell = Tx(2, new DateTime(2025, 2, 1), SecurityPostingSubType.Tax, -30m, null);

        decimal result = SecurityCashflowHelper.NetDividends([dividend, taxOnSell]);

        Assert.Equal(70m, result);
    }
}
