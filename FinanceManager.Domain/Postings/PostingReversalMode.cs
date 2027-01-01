namespace FinanceManager.Domain.Postings;

/// <summary>
/// Reversal handling modes of the reconciliation view on bank postings
/// (canonical reference: Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md, chapter 8).
/// </summary>
public enum PostingReversalMode
{
    /// <summary>
    /// Removes complete reversal pairs entirely — both the reversal postings and the reversed
    /// originals, even across period boundaries. This is the default and the factual truth
    /// for reconciliation against an external bank statement.
    /// </summary>
    ExcludeReversalPairs = 0,

    /// <summary>
    /// Delivers all postings unfiltered, including both sides of reversal pairs (forensic view).
    /// </summary>
    IncludeAll = 1,

    /// <summary>
    /// Raw sum including inverted reversal signs without any pair checking — the canonical
    /// money-side truth. Because reversal postings already carry negated amounts in this system,
    /// the values are numerically identical to <see cref="IncludeAll"/>; the distinction is the
    /// contractual intent. For complete pairs the amount sums are numerically identical to
    /// <see cref="ExcludeReversalPairs"/>.
    /// </summary>
    Netted = 2
}
