namespace FinanceManager.Shared.Dtos.Postings;

/// <summary>
/// Validation result for a posting reversal request.
/// </summary>
/// <param name="IsValid">Indicates whether the reversal can proceed.</param>
/// <param name="Errors">List of validation errors if the reversal cannot proceed.</param>
/// <returns>The result.</returns>
public sealed record ReversalValidationDto(
    bool IsValid,
    IReadOnlyList<string> Errors)
{
    /// <summary>
    /// Machine-readable error kinds, index-aligned with <see cref="Errors"/>. Additive contract
    /// member: older payloads without this property deserialize to an empty list, and consumers
    /// must treat a missing/empty list as "unclassified" rather than as a specific kind.
    /// </summary>
    public IReadOnlyList<ReversalValidationErrorKind> ErrorKinds { get; init; } = [];
}
