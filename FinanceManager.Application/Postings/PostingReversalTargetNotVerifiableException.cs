namespace FinanceManager.Application.Postings;

/// <summary>
/// Thrown when a posting reversal is attempted on a posting whose existence or ownership cannot
/// be verified for the caller: the posting does not exist, it verifiably belongs to another
/// owner, or the ownership of its posting group is not fully resolvable (missing references or
/// inconsistent owners). These cases are deliberately indistinguishable for the caller —
/// public surfaces normalize them to 404 semantics so the existence of foreign postings cannot
/// be probed. Derives from <see cref="InvalidOperationException"/> so existing callers that
/// catch the general validation failure keep working; consumers that need the normalized
/// existence representation (REST 404, MCP <c>Err_TargetGone</c>) can catch this type without
/// matching message texts.
/// </summary>
public sealed class PostingReversalTargetNotVerifiableException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">The validation failure message describing why the reversal target cannot be verified.</param>
    public PostingReversalTargetNotVerifiableException(string message)
        : base(message)
    { }
}
