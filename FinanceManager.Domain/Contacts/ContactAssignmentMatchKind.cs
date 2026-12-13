namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Machine-readable kind of a contact assignment decision produced by <see cref="ContactMatcher"/>.
/// </summary>
public enum ContactAssignmentMatchKind
{
    /// <summary>No contact matched at all.</summary>
    None = 0,

    /// <summary>A unique contact matched via its name or one of its alias patterns.</summary>
    NameOrAlias = 1,

    /// <summary>A unique subject contact matched in the second phase of a payment intermediary entry.</summary>
    PaymentIntermediarySubject = 2,

    /// <summary>A unique payment intermediary matched the recipient but no subject contact was found; the intermediary is assigned without accounting.</summary>
    PaymentIntermediaryFallback = 3,

    /// <summary>A unique foreign bank matched and the assignment is redirected to the owner's self contact cost-neutrally.</summary>
    ForeignBankToSelf = 4,

    /// <summary>The recipient was empty and the account's bank contact is assigned as a fallback.</summary>
    EmptyRecipientBankFallback = 5,

    /// <summary>Multiple distinct contacts matched the recipient; no automatic assignment is performed.</summary>
    AmbiguousRecipient = 6,

    /// <summary>A unique payment intermediary matched the recipient but multiple distinct contacts matched the subject; no assignment is performed.</summary>
    AmbiguousPaymentIntermediarySubject = 7
}
