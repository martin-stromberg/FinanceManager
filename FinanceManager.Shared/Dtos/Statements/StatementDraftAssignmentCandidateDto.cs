namespace FinanceManager.Shared.Dtos.Statements;
/// <summary>A statement available for assignment.</summary>
/// <param name="DraftId">Candidate identifier.</param>
/// <param name="OriginalFileName">Readable file name.</param>
/// <returns>The result.</returns>
public sealed record StatementDraftAssignmentCandidateDto(Guid DraftId, string OriginalFileName);
