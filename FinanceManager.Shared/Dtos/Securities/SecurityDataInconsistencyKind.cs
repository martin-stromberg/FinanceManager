namespace FinanceManager.Shared.Dtos.Securities;

/// <summary>
/// Classifies why a security posting was excluded from (or only partially counted in) the effective
/// transaction basis used by the portfolio report and the single-security return analysis (Issue #740).
/// </summary>
public enum SecurityDataInconsistencyKind
{
    /// <summary>The posting references a reversal/original that does not exist for this security.</summary>
    CounterpartMissing = 0,

    /// <summary>The referenced counterpart exists but does not link back to this posting.</summary>
    CounterpartNotLinkedBack = 1,

    /// <summary>The posting and its counterpart link back to each other, but no pair criterion is met.</summary>
    CounterpartMismatch = 2,

    /// <summary>A fee or tax posting excluded because every main posting of its group was eliminated or excluded.</summary>
    GroupPartiallyReversed = 3,

    /// <summary>A negative-quantity buy without a usable reversal link, resolved via quantity/date matching.</summary>
    UnlinkedReversal = 4,

    /// <summary>Open FIFO lots remain although the active quantity is zero or negative.</summary>
    PhantomPosition = 5
}
