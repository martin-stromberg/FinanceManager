namespace FinanceManager.Shared.Dtos.Securities;

/// <summary>
/// Classifies data-quality findings in the effective transaction basis used by the portfolio report
/// and the single-security return analysis. Except for complete reversal pairs and the narrow group
/// rule for fees/taxes, diagnosed postings remain effective and are neither matched nor trimmed.
/// </summary>
public enum SecurityDataInconsistencyKind
{
    /// <summary>The posting references a reversal/original that does not exist for this security; the posting remains effective.</summary>
    CounterpartMissing = 0,

    /// <summary>The referenced counterpart exists but does not link back to this posting; both postings remain effective.</summary>
    CounterpartNotLinkedBack = 1,

    /// <summary>A complete reversal pair has inconsistent values, or a reversal-linked cluster is not an isolated complete pair.</summary>
    CounterpartMismatch = 2,

    /// <summary>A fee or tax posting is inactive because every main posting of its group was eliminated through complete reversal pairs.</summary>
    GroupPartiallyReversed = 3,

    /// <summary>A negative-quantity buy without any reversal reference; it remains effective with its signed quantity and is never matched or trimmed.</summary>
    UnlinkedReversal = 4,

    /// <summary>Open FIFO lots remain although the signed net quantity is zero or negative.</summary>
    PhantomPosition = 5
}
