namespace FinanceManager.Application.Postings;

/// <summary>
/// Thrown when a posting reversal is attempted on a posting that has already been reversed —
/// including the loss of a concurrency race against a competing reversal. Derives from
/// <see cref="InvalidOperationException"/> so existing callers that catch the general
/// validation failure keep working; consumers that need the specific fachliche Bedingung
/// (e.g. MCP error classification) can catch this type without matching message texts.
/// </summary>
public sealed class PostingAlreadyReversedException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">The validation failure message describing the already-reversed condition.</param>
    public PostingAlreadyReversedException(string message)
        : base(message)
    { }
}
