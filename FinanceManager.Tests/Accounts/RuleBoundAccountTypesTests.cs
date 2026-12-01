using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Tests.Accounts;

/// <summary>
/// Covers the central <see cref="RuleBoundAccountTypes"/> definition: only <see cref="AccountType.CreditCard"/>
/// is rule-bound today; the set is the single source shared by UI prompt, server guard and MCP schema.
/// </summary>
public sealed class RuleBoundAccountTypesTests
{
    /// <summary>
    /// The complete rule-bound member list must be asserted — a silently extended set would change
    /// the confirmation surface without a failing test.
    /// </summary>
    [Fact]
    public void All_ShouldContainExactlyCreditCard()
    {
        Assert.Equal(new[] { AccountType.CreditCard }, RuleBoundAccountTypes.All);
    }

    /// <summary>
    /// <see cref="AccountType.CreditCard"/> must resolve as rule-bound; every other member must not.
    /// </summary>
    [Fact]
    public void IsRuleBound_ShouldMatchCatalog()
    {
        Assert.True(RuleBoundAccountTypes.IsRuleBound(AccountType.CreditCard));
        Assert.False(RuleBoundAccountTypes.IsRuleBound(AccountType.Giro));
        Assert.False(RuleBoundAccountTypes.IsRuleBound(AccountType.Savings));
    }
}
