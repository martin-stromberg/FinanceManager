namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Pure result of the two-phase, uniqueness-based contact assignment decision of <see cref="ContactMatcher"/>.
/// </summary>
public sealed class ContactAssignmentDecision
{
    /// <summary>Machine-readable kind of the decision.</summary>
    public ContactAssignmentMatchKind Kind { get; init; } = ContactAssignmentMatchKind.None;

    /// <summary>The contact id to assign; <c>null</c> when there is no unique assignment.</summary>
    public Guid? ContactId { get; init; }

    /// <summary>When <c>true</c> the contact is assigned without marking the entry as accounted (payment intermediary semantics).</summary>
    public bool AssignWithoutAccounting { get; init; }

    /// <summary>When <c>true</c> the entry should be marked cost-neutral.</summary>
    public bool IsCostNeutral { get; init; }

    /// <summary>The ambiguity candidates for <see cref="ContactAssignmentMatchKind.AmbiguousRecipient"/> and
    /// <see cref="ContactAssignmentMatchKind.AmbiguousPaymentIntermediarySubject"/>; empty otherwise.</summary>
    public IReadOnlyList<ContactMatchCandidate> AmbiguityCandidates { get; init; } = [];
}
