using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Builds <see cref="Posting"/> pairs that mirror the two real reversal-producing mechanisms covered
/// by Issue #740: the manual storno service (<c>PostingReversalService</c>, exact negated
/// counter-posting with its own <c>GroupId</c>) and the automatic preliminary-posting replacement
/// (<c>StatementDraftService.ReversePreliminaryPostingsAsync</c>, zero amounts, no counter-quantity).
/// </summary>
public static class SecurityReversalTestData
{
    /// <summary>An original posting together with its reversal.</summary>
    /// <param name="Original">The original posting.</param>
    /// <param name="Reversal">The posting that reverses <paramref name="Original"/>.</param>
    /// <returns>An original/reversal posting pair.</returns>
    public sealed record PostingPair(Posting Original, Posting Reversal);

    /// <summary>A main posting's original/reversal pair together with its linked fee/tax original/reversal pair.</summary>
    /// <param name="MainOriginal">The main posting's original.</param>
    /// <param name="MainReversal">The posting that reverses <paramref name="MainOriginal"/>.</param>
    /// <param name="FeeOriginal">The linked fee/tax posting's original.</param>
    /// <param name="FeeReversal">The posting that reverses <paramref name="FeeOriginal"/>.</param>
    /// <returns>A main posting pair and a fee/tax posting pair.</returns>
    public sealed record LinkedPairWithFee(Posting MainOriginal, Posting MainReversal, Posting FeeOriginal, Posting FeeReversal);

    /// <summary>
    /// Builds a single, standalone <see cref="Posting"/> with a fresh id, no reversal references and no
    /// preliminary flag - the common case needed by many reversal-pipeline tests that otherwise repeat
    /// the same <c>new Posting(...)</c>/<c>SetGroup(...)</c> block.
    /// </summary>
    /// <param name="securityId">Security the posting belongs to.</param>
    /// <param name="date">Booking date.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="amount">Signed amount.</param>
    /// <param name="quantity">Signed quantity, or <c>null</c> for amount-only postings.</param>
    /// <param name="groupId">Posting group id; a fresh <see cref="Guid"/> is used when omitted.</param>
    /// <returns>The posting.</returns>
    public static Posting CreatePosting(
        Guid securityId, DateTime date, SecurityPostingSubType type, decimal amount, decimal? quantity, Guid? groupId = null)
    {
        var posting = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            date, amount, null, null, null, type, quantity);
        posting.SetGroup(groupId ?? Guid.NewGuid());
        return posting;
    }

    /// <summary>
    /// Builds a fully consistent, mutually linked reversal pair as produced by the manual storno
    /// service: same subtype, exactly negated amount and quantity, each with its own <c>GroupId</c>.
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="amount">Signed amount of the original posting; the reversal gets the exact negation.</param>
    /// <param name="quantity">Signed quantity of the original posting, or <c>null</c>; the reversal gets the exact negation.</param>
    /// <param name="reversingUserId">User id recorded as having initiated the reversal.</param>
    /// <returns>The original posting and its linked reversal posting.</returns>
    public static PostingPair CreateLinkedPair(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType type, decimal amount, decimal? quantity, Guid reversingUserId)
    {
        var original = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, amount, null, null, null, type, quantity);
        original.SetGroup(Guid.NewGuid());

        var reversal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, -amount, null, null, null, type, quantity.HasValue ? -quantity.Value : null);
        reversal.SetGroup(Guid.NewGuid());

        original.SetReversedBy(reversal, reversingUserId);
        reversal.SetReversalFor(original);

        return new PostingPair(original, reversal);
    }

    /// <summary>
    /// Builds a preliminary posting together with the zero-amount, quantity-less counter-posting that
    /// <c>ReversePreliminaryPostingsAsync</c> creates when a real bank statement books the same trade.
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="originalQuantity">Quantity of the preliminary original posting, or <c>null</c>.</param>
    /// <returns>The preliminary original posting and its replacement counter-posting.</returns>
    public static PostingPair CreatePreliminaryReplacement(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType type, decimal? originalQuantity)
    {
        var original = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, 0m, null, null, null, type, originalQuantity);
        original.SetIsPreliminary(true);
        original.SetGroup(Guid.NewGuid());

        var replacement = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, 0m, null, null, null, type, null);
        replacement.SetGroup(Guid.NewGuid());

        original.SetReversedBy(replacement, Guid.NewGuid());
        replacement.SetReversalFor(original);

        return new PostingPair(original, replacement);
    }

    /// <summary>
    /// Builds an unlinked negative-quantity reversal buy with no reference to any original posting,
    /// as found in historical corrections made before the reversal link columns existed.
    /// </summary>
    /// <param name="securityId">Security the posting belongs to.</param>
    /// <param name="bookingDate">Booking date.</param>
    /// <param name="amount">Positive amount (money flowing back in).</param>
    /// <param name="quantity">Positive quantity magnitude being reversed; stored as a negative buy quantity.</param>
    /// <returns>The unlinked reversal buy posting.</returns>
    public static Posting CreateUnlinkedReversalBuy(Guid securityId, DateTime bookingDate, decimal amount, decimal quantity)
    {
        var posting = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, amount, null, null, null, SecurityPostingSubType.Buy, -quantity);
        posting.SetGroup(Guid.NewGuid());
        return posting;
    }

    /// <summary>
    /// Builds a one-sided reversal link where only the reversal posting points back at the original,
    /// which itself carries no reciprocal reference (<c>CounterpartNotLinkedBack</c>).
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="amount">Signed amount of the original posting; the reversal gets the exact negation.</param>
    /// <param name="quantity">Signed quantity of the original posting, or <c>null</c>; the reversal gets the exact negation.</param>
    /// <returns>The unmarked original posting and the reversal posting that only points at it.</returns>
    public static PostingPair CreateOneSidedReversalLink(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType type, decimal amount, decimal? quantity)
    {
        var original = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, amount, null, null, null, type, quantity);
        original.SetGroup(Guid.NewGuid());

        var reversal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, -amount, null, null, null, type, quantity.HasValue ? -quantity.Value : null);
        reversal.SetGroup(Guid.NewGuid());
        reversal.SetReversalFor(original);

        return new PostingPair(original, reversal);
    }

    /// <summary>
    /// Builds the opposite one-sided reversal link: only the original posting points at the reversal
    /// via <see cref="Posting.SetReversedBy"/>, while the reversal posting carries no reciprocal
    /// <see cref="Posting.ReversalForPostingId"/> reference back (<c>CounterpartNotLinkedBack</c>,
    /// mirror direction of <see cref="CreateOneSidedReversalLink"/>).
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="amount">Signed amount of the original posting; the reversal gets the exact negation.</param>
    /// <param name="quantity">Signed quantity of the original posting, or <c>null</c>; the reversal gets the exact negation.</param>
    /// <param name="reversingUserId">User id recorded as having initiated the reversal.</param>
    /// <returns>The marked original posting and the reversal posting that carries no back-reference.</returns>
    public static PostingPair CreateReverseOneSidedReversalLink(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType type, decimal amount, decimal? quantity, Guid reversingUserId)
    {
        var original = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, amount, null, null, null, type, quantity);
        original.SetGroup(Guid.NewGuid());

        var reversal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, -amount, null, null, null, type, quantity.HasValue ? -quantity.Value : null);
        reversal.SetGroup(Guid.NewGuid());

        original.SetReversedBy(reversal, reversingUserId);

        return new PostingPair(original, reversal);
    }

    /// <summary>
    /// Builds a mutually linked pair (both reversal references set, same reporting pattern as
    /// <see cref="CreateLinkedPair"/>) whose amount and/or quantity are explicitly supplied for both
    /// sides instead of being derived as the exact negation, so a <c>CounterpartMismatch</c> can be
    /// produced deliberately (e.g. the "Xtrackers" pattern of inconsistent reversal signs).
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="type">Security posting subtype shared by both postings.</param>
    /// <param name="originalAmount">Signed amount of the original posting.</param>
    /// <param name="originalQuantity">Signed quantity of the original posting, or <c>null</c>.</param>
    /// <param name="reversalAmount">Signed amount of the reversal posting (not necessarily the exact negation).</param>
    /// <param name="reversalQuantity">Signed quantity of the reversal posting, or <c>null</c> (not necessarily the exact negation).</param>
    /// <param name="reversingUserId">User id recorded as having initiated the reversal.</param>
    /// <returns>The original posting and its mutually linked, value-mismatched counterpart.</returns>
    public static PostingPair CreateMismatchedPair(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType type,
        decimal originalAmount, decimal? originalQuantity, decimal reversalAmount, decimal? reversalQuantity, Guid reversingUserId)
    {
        var original = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, originalAmount, null, null, null, type, originalQuantity);
        original.SetGroup(Guid.NewGuid());

        var reversal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, reversalAmount, null, null, null, type, reversalQuantity);
        reversal.SetGroup(Guid.NewGuid());

        original.SetReversedBy(reversal, reversingUserId);
        reversal.SetReversalFor(original);

        return new PostingPair(original, reversal);
    }

    /// <summary>
    /// Builds a fully consistent reversal pair for a main posting (e.g. a Buy) together with a second,
    /// linked fee/tax pair that shares the main original's <see cref="Posting.GroupId"/>, mirroring the
    /// real storno service: the storno is applied group-wide in one atomic operation, and that single
    /// operation gives every reversal posting it creates the same one fresh <c>GroupId</c> - so the main
    /// reversal and the fee/tax reversal here share that one <c>GroupId</c> too, while the original fee/tax
    /// joins the main original's group for the completeness check (step 7).
    /// </summary>
    /// <param name="securityId">Security the postings belong to.</param>
    /// <param name="bookingDate">Booking date shared by all four postings.</param>
    /// <param name="mainType">Security posting subtype of the main posting (e.g. Buy or Sell).</param>
    /// <param name="mainAmount">Signed amount of the main original posting.</param>
    /// <param name="mainQuantity">Signed quantity of the main original posting, or <c>null</c>.</param>
    /// <param name="feeType">Security posting subtype of the linked fee/tax posting (Fee or Tax).</param>
    /// <param name="feeAmount">Signed amount of the fee/tax original posting (fees/taxes carry no quantity).</param>
    /// <param name="reversingUserId">User id recorded as having initiated both reversals.</param>
    /// <returns>The main original/reversal pair and the fee/tax original/reversal pair.</returns>
    public static LinkedPairWithFee CreateLinkedPairWithFee(
        Guid securityId, DateTime bookingDate, SecurityPostingSubType mainType, decimal mainAmount, decimal? mainQuantity,
        SecurityPostingSubType feeType, decimal feeAmount, Guid reversingUserId)
    {
        var (mainOriginal, mainReversal) = CreateLinkedPair(securityId, bookingDate, mainType, mainAmount, mainQuantity, reversingUserId);

        var feeOriginal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, feeAmount, null, null, null, feeType, null);
        feeOriginal.SetGroup(mainOriginal.GroupId);

        var feeReversal = new Posting(
            Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, -feeAmount, null, null, null, feeType, null);

        // PostingReversalService reverses every posting of a shared GroupId in one atomic operation and
        // gives all of that operation's reversal postings the same single new GroupId (ReverseAsync,
        // "newGroupId"); the main posting and its fee/tax here are reversed together, so their reversals
        // must share that one new GroupId too, not each get their own.
        var sharedReversalGroupId = Guid.NewGuid();
        mainReversal.SetGroup(sharedReversalGroupId);
        feeReversal.SetGroup(sharedReversalGroupId);

        feeOriginal.SetReversedBy(feeReversal, reversingUserId);
        feeReversal.SetReversalFor(feeOriginal);

        return new LinkedPairWithFee(mainOriginal, mainReversal, feeOriginal, feeReversal);
    }
}
