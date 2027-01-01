namespace FinanceManager.Shared.Dtos.Statements;

/// <summary>
/// Entry detail response payload including neighbors and split info.
/// </summary>
/// <param name="DraftId">The draft id.</param>
/// <param name="OriginalFileName">The original file name.</param>
/// <param name="Entry">The entry.</param>
/// <param name="PrevEntryId">The prev entry id.</param>
/// <param name="NextEntryId">The next entry id.</param>
/// <param name="NextOpenEntryId">The next open entry id.</param>
/// <param name="SplitSum">The split sum.</param>
/// <param name="Difference">The difference.</param>
/// <param name="BankContactId">The bank contact id.</param>
/// <param name="IsSplitDraft">Whether the containing draft is assigned to an entry as its split draft.</param>
/// <returns>The result.</returns>
public sealed record StatementDraftEntryDetailDto(
    Guid DraftId,
    string OriginalFileName,
    StatementDraftEntryDto Entry,
    Guid? PrevEntryId,
    Guid? NextEntryId,
    Guid? NextOpenEntryId,
    decimal? SplitSum,
    decimal? Difference,
    Guid? BankContactId,
    bool IsSplitDraft = false
)
{
    /// <summary>
    /// Contact candidates of a currently ambiguous contact resolution. Always an array;
    /// empty means no current ambiguity / no candidates to display. Sorted alphabetically.
    /// </summary>
    public IReadOnlyList<FinanceManager.Shared.Dtos.Contacts.ContactCandidateDto> ContactCandidates { get; init; } = [];
}
