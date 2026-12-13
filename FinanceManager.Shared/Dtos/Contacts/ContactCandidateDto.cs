using System.Collections.Generic;

namespace FinanceManager.Shared.Dtos.Contacts;

/// <summary>
/// API transport of a single contact candidate of an ambiguous statement draft entry.
/// The additional distinguishing properties are additive and optional so that payloads
/// without them (older backups/recordings or minimal producers) still deserialize.
/// </summary>
/// <param name="ContactId">The candidate contact id; never empty.</param>
/// <param name="Name">The current display name of the contact; never null.</param>
/// <param name="Type">The contact type of the candidate when known; otherwise <c>null</c>.</param>
/// <param name="CategoryName">The display name of the contact category when assigned; otherwise <c>null</c>.</param>
/// <param name="Description">The optional description text of the contact; otherwise <c>null</c>.</param>
/// <param name="MatchedByName">Whether the candidate matched via the contact name.</param>
/// <param name="MatchedByAlias">Whether the candidate matched via an alias pattern.</param>
/// <param name="MatchedPatterns">The alias patterns that matched; empty when none.</param>
/// <returns>The result.</returns>
public sealed record ContactCandidateDto(
    Guid ContactId,
    string Name,
    ContactType? Type = null,
    string? CategoryName = null,
    string? Description = null,
    bool MatchedByName = false,
    bool MatchedByAlias = false,
    IReadOnlyList<string>? MatchedPatterns = null);
