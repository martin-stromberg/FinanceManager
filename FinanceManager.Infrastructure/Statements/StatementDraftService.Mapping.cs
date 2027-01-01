using FinanceManager.Domain.Statements;

namespace FinanceManager.Infrastructure.Statements;

public sealed partial class StatementDraftService
{
    private sealed record SplitParentReference(Guid ParentDraftId, Guid ParentEntryId, decimal ParentEntryAmount);

    private static StatementDraftDto Map(StatementDraft draft)
    {
        var total = draft.Entries.Sum(e => e.Amount);
        return new StatementDraftDto(
            draft.Id,
            draft.OriginalFileName,
            draft.Description,
            draft.DetectedAccountId,
            null,
            null,
            draft.Status,
            total,
            false,
            null,
            null,
            null,
            draft.UploadGroupId,
            draft.Entries.Select(e => Map(e)).ToList(),
            draft.IsPreliminary);
    }

    private static StatementDraftEntryDto Map(StatementDraftEntry e)
    {
        return new StatementDraftEntryDto(
            e.Id,
            e.EntryNumber,
            e.BookingDate,
            e.ValutaDate,
            e.Amount,
            e.CurrencyCode,
            e.Subject,
            e.RecipientName,
            e.BookingDescription,
            e.IsAnnounced,
            e.IsCostNeutral,
            e.Status,
            e.ContactId,
            e.SavingsPlanId,
            e.ArchiveSavingsPlanOnBooking,
            e.SplitDraftId,
            e.SecurityId,
            e.SecurityTransactionType,
            e.SecurityQuantity,
            e.SecurityFeeAmount,
            e.SecurityTaxAmount,
            e.PostingType,
            e.IsPostingTypeManual,
            e.IsContactManual);
    }

    private static StatementDraftDto Map(StatementDraft draft, IDictionary<Guid, SplitParentReference> splitRefLookup, AccountDto? account = null)
    {
        var total = draft.Entries.Sum(e => e.Amount);
        splitRefLookup.TryGetValue(draft.Id, out var refInfo);
        Guid? parentDraftId = refInfo?.ParentDraftId;
        Guid? parentEntryId = refInfo?.ParentEntryId;
        decimal? parentEntryAmount = refInfo?.ParentEntryAmount;

        return new StatementDraftDto(
            draft.Id,
            draft.OriginalFileName,
            draft.Description,
            draft.DetectedAccountId,
            account?.BankContactId,
            account?.SymbolAttachmentId,
            draft.Status,
            total,
            parentDraftId != null,
            parentDraftId,
            parentEntryId,
            parentEntryAmount,
            draft.UploadGroupId,
            draft.Entries.Select(e => new StatementDraftEntryDto(
                e.Id,
                e.EntryNumber,
                e.BookingDate,
                e.ValutaDate,
                e.Amount,
                e.CurrencyCode,
                e.Subject,
                e.RecipientName,
                e.BookingDescription,
                e.IsAnnounced,
                e.IsCostNeutral,
                e.Status,
                e.ContactId,
                e.SavingsPlanId,
                e.ArchiveSavingsPlanOnBooking,
                e.SplitDraftId,
                e.SecurityId,
                e.SecurityTransactionType,
                e.SecurityQuantity,
                e.SecurityFeeAmount,
                e.SecurityTaxAmount,
                e.PostingType,
                e.IsPostingTypeManual,
                    e.IsContactManual)).ToList(),
            draft.IsPreliminary);
    }
}
