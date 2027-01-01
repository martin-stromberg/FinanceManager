using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// A single posting diagnosed by <see cref="SecurityReversalResolver"/> as part of an inconsistent
/// reversal shape or group rule. Most diagnosed postings remain effective; only anomalously diagnosed
/// complete pairs and group-inactive fees/taxes leave the effective basis.
/// </summary>
/// <param name="PostingId">Id of the affected posting.</param>
/// <param name="Type">Security posting sub-type.</param>
/// <param name="Date">Booking date of the affected posting.</param>
/// <param name="Kind">Classified reversal or group data-quality finding.</param>
/// <param name="RemainsEffective">Whether the diagnosed posting remains in the effective calculation basis.
/// Complete anomalous reversal pairs and group-inactive fees/taxes are diagnosed but not effective.</param>
/// <returns>The result.</returns>
public sealed record SecurityPostingInconsistency(
    Guid PostingId,
    SecurityPostingSubType Type,
    DateTime Date,
    SecurityDataInconsistencyKind Kind,
    bool RemainsEffective = true);
