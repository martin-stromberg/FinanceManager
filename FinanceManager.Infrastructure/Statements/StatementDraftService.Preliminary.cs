using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Common;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FinanceManager.Infrastructure.Statements;

public sealed partial class StatementDraftService
{
    private sealed record PreliminaryReversalPair(Posting Original, Posting Reversal, decimal OriginalAmount);

    private sealed class PreliminaryPostingClaimLostException : InvalidOperationException
    {
        public PreliminaryPostingClaimLostException(Guid postingId, Exception? innerException = null)
            : base($"The preliminary posting {postingId} was already claimed by a concurrent booking.", innerException)
        {
            PostingId = postingId;
        }

        public Guid PostingId { get; }
    }

    /// <summary>
    /// Creates a new preliminary (provisional) statement draft for the specified account.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="accountId">Identifier of the bank account for which the preliminary draft is created.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="description">Optional description text stored on the preliminary draft.</param>
    /// <returns>The created <see cref="StatementDraftDto"/>; otherwise <c>null</c> when the account does not exist or is not owned.</returns>
    public async Task<StatementDraftDto?> CreatePreliminaryDraftAsync(Guid ownerUserId, Guid accountId, CancellationToken ct, string? description = null)
    {
        var account = await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId && a.OwnerUserId == ownerUserId, ct);
        if (account == null)
        {
            return null;
        }

        var dateText = DateTime.Today.ToString("d", CultureInfo.CurrentCulture);
        var draft = new StatementDraft(
            ownerUserId,
            "Preliminary",
            null,
            description ?? $"Preliminary bookings of {dateText}");

        draft.SetDetectedAccount(accountId);
        draft.MarkAsPreliminary();

        draft.AddEntry(
            DateTime.Today,
            0m,
            string.Empty,
            null,
            DateTime.Today,
            null,
            null,
            false,
            false);

        _db.StatementDrafts.Add(draft);
        await _db.SaveChangesAsync(ct);

        return Map(draft);
    }

    /// <summary>
    /// Reverses all preliminary (provisional) postings for the specified bank account.
    /// The original postings are zeroed and marked as reversed; a marker reversal posting
    /// is created for each group so that the traceability is preserved.
    /// </summary>
    /// <param name="accountId">Identifier of the bank account whose preliminary postings should be reversed.</param>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="securityIdsToInvalidate">Operation-local collection that receives the security ids of reversed
    /// preliminary security postings, so their return-analysis caches can be invalidated after the booking commit -
    /// even when the final booking does not contain the same security again.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task ReversePreliminaryPostingsAsync(Guid accountId, Guid ownerUserId, HashSet<Guid> securityIdsToInvalidate, CancellationToken ct)
    {
        var preliminaryBankPostings = await _db.Postings
            .Where(p => p.AccountId == accountId && p.Kind == PostingKind.Bank && p.IsPreliminary && !p.ReversedByPostingId.HasValue)
            .ToListAsync(ct);

        if (preliminaryBankPostings.Count == 0)
        {
            return;
        }

        var groupIds = preliminaryBankPostings.Select(p => p.GroupId).Distinct().ToList();
        var allGroupPostings = await _db.Postings
            .Where(p => groupIds.Contains(p.GroupId) && !p.ReversedByPostingId.HasValue)
            .ToListAsync(ct);

        foreach (var preliminarySecurityPosting in allGroupPostings.Where(p => p.Kind == PostingKind.Security && p.SecurityId.HasValue))
        {
            securityIdsToInvalidate.Add(preliminarySecurityPosting.SecurityId!.Value);
        }

        var reversalPairs = allGroupPostings
            .OrderBy(p => p.Id)
            .Select(CreatePreliminaryReversalPair)
            .ToList();
        foreach (var pair in reversalPairs)
        {
            _db.Postings.Add(pair.Reversal);
        }

        foreach (var pair in reversalPairs)
        {
            await ClaimPreliminaryPostingForReplacementAsync(pair, ownerUserId, ct);
        }

        var balanceDeltas = new List<AccountBalanceDelta>();
        foreach (var pair in reversalPairs)
        {
            if (pair.OriginalAmount == 0m)
            {
                continue;
            }

            await _aggregateService.ApplyAmountDeltaAsync(pair.Original, -pair.OriginalAmount, ct);
            if (pair.Original.Kind == PostingKind.Bank && pair.Original.AccountId.HasValue)
            {
                balanceDeltas.Add(new AccountBalanceDelta(pair.Original.AccountId.Value, -pair.OriginalAmount));
            }
        }

        await AccountBalanceDeltaApplier.ApplyAsync(_db, balanceDeltas, ct);
    }

    private static PreliminaryReversalPair CreatePreliminaryReversalPair(Posting original)
    {
        var reversal = new Posting(
            sourceId: Guid.NewGuid(),
            kind: original.Kind,
            accountId: original.AccountId,
            contactId: original.ContactId,
            savingsPlanId: original.SavingsPlanId,
            securityId: original.SecurityId,
            bookingDate: original.BookingDate,
            valutaDate: original.ValutaDate,
            amount: 0m,
            subject: original.Subject != null ? $"REVERSAL: {original.Subject}" : "REVERSAL",
            recipientName: original.RecipientName,
            description: original.Description,
            securitySubType: original.SecuritySubType,
            quantity: null)
            .SetGroup(Guid.NewGuid())
            .SetIsPreliminary(false);
        return new PreliminaryReversalPair(original, reversal, original.Amount);
    }

    private async Task ClaimPreliminaryPostingForReplacementAsync(PreliminaryReversalPair pair, Guid ownerUserId, CancellationToken ct)
    {
        pair.Original.ZeroAmount(pair.OriginalAmount);
        pair.Original.SetReversedBy(pair.Reversal, ownerUserId);
        pair.Reversal.SetReversalFor(pair.Original);
        if (!_db.Database.IsRelational())
        {
            return;
        }

        int claimedRows;
        try
        {
            claimedRows = await _db.Postings
                .Where(p => p.Id == pair.Original.Id && p.ReversedByPostingId == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Amount, pair.Original.Amount)
                    .SetProperty(p => p.OriginalAmount, pair.Original.OriginalAmount)
                    .SetProperty(p => p.ReversedByPostingId, pair.Reversal.Id)
                    .SetProperty(p => p.ReversedByUserId, ownerUserId)
                    .SetProperty(p => p.ReversedAtUtc, pair.Original.ReversedAtUtc)
                    .SetProperty(p => p.ModifiedUtc, pair.Original.ModifiedUtc), ct);
        }
        catch (Exception ex) when (SqliteLockContentionDetector.IsContention(ex))
        {
            throw new PreliminaryPostingClaimLostException(pair.Original.Id, ex);
        }

        if (claimedRows != 1)
        {
            throw new PreliminaryPostingClaimLostException(pair.Original.Id);
        }
    }

}
