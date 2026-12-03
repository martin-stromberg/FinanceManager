namespace FinanceManager.Shared.Dtos.Accounts;

/// <summary>
/// Central, extensible set of rule-bound <see cref="AccountType"/> values. A rule-bound
/// account type carries domain rules that depend on the current type (for example the
/// credit-card settlement rule: statement drafts of a <see cref="AccountType.CreditCard"/>
/// account may only be booked indirectly as a split of a parent giro statement entry).
/// Changing the type of an existing account to or from a rule-bound type therefore
/// requires explicit confirmation. This is the single source shared by the UI safety
/// prompt, the server-side guard in the account service and the MCP tool schema text.
/// </summary>
public static class RuleBoundAccountTypes
{
    /// <summary>
    /// All rule-bound account types. Currently only <see cref="AccountType.CreditCard"/>.
    /// </summary>
    public static readonly IReadOnlyCollection<AccountType> All = new[] { AccountType.CreditCard };

    /// <summary>
    /// Error code produced when an account-type change to or from a rule-bound type is attempted
    /// without explicit confirmation. Shared between the domain guard (thrown as the
    /// <see cref="InvalidOperationException"/> message) and the API layer that translates the
    /// rejection into HTTP 400, so the wire contract does not depend on a string literal per layer.
    /// </summary>
    public const string TypeChangeRequiresConfirmationErrorCode = "Err_AccountTypeChangeRequiresConfirmation";

    /// <summary>
    /// Determines whether the specified account type is rule-bound.
    /// </summary>
    /// <param name="type">The account type to check.</param>
    /// <returns><c>true</c> when the type is rule-bound; otherwise <c>false</c>.</returns>
    public static bool IsRuleBound(AccountType type) => All.Contains(type);
}
