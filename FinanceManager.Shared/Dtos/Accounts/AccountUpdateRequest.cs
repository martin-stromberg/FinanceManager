using System.ComponentModel.DataAnnotations;

namespace FinanceManager.Shared.Dtos.Accounts;

/// <summary>
/// Request payload to update an existing bank account.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Type">The new account type, or <c>null</c> to keep the stored type — a PUT body without <c>type</c> must not reset the type to the enum default.</param>
/// <param name="Iban">The iban.</param>
/// <param name="BankContactId">The bank contact id.</param>
/// <param name="NewBankContactName">The new bank contact name.</param>
/// <param name="SymbolAttachmentId">The symbol attachment id.</param>
/// <param name="SavingsPlanExpectation">The savings plan expectation.</param>
/// <param name="SecurityProcessingEnabled">The security processing enabled.</param>
/// <param name="Archived">The archived.</param>
/// <param name="IsCollectionAccount">The is collection account.</param>
/// <param name="ConfirmRuleBoundTypeChange">Explicit confirmation required when changing the account type to or from a rule-bound type (<see cref="RuleBoundAccountTypes"/>); without it the server rejects the update with HTTP 400.</param>
/// <returns>The result.</returns>
public sealed record AccountUpdateRequest(
    [Required, MinLength(2)] string Name,
    AccountType? Type,
    string? Iban,
    Guid? BankContactId,
    string? NewBankContactName,
    Guid? SymbolAttachmentId,
    SavingsPlanExpectation SavingsPlanExpectation,
    bool SecurityProcessingEnabled = true,
    bool Archived = false,
    bool IsCollectionAccount = false,
    bool ConfirmRuleBoundTypeChange = false);
