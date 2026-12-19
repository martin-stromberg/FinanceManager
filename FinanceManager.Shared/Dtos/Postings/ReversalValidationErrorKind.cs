namespace FinanceManager.Shared.Dtos.Postings;

/// <summary>
/// Machine-readable classification of a posting reversal validation error. The kind is stable
/// API surface; the accompanying human-readable error text may be rephrased freely.
/// </summary>
public enum ReversalValidationErrorKind
{
    /// <summary>The posting does not exist.</summary>
    NotFound = 0,

    /// <summary>No owner can be resolved through any reference of the posting or its group.</summary>
    OwnerNotResolvable = 1,

    /// <summary>The posting references or its group belong to inconsistent owners.</summary>
    InconsistentOwners = 2,

    /// <summary>The requesting user is not the owner of the posting.</summary>
    NotAuthorized = 3,

    /// <summary>The posting has already been reversed.</summary>
    AlreadyReversed = 4,

    /// <summary>The posting is itself a reversal and cannot be reversed again.</summary>
    IsReversal = 5,

    /// <summary>A member of the posting group is already reversed (all-or-nothing policy).</summary>
    PartiallyReversedGroup = 6,

    /// <summary>The posting group contains no bank posting with an account as reversal draft basis.</summary>
    NoBankDraftSource = 7
}
