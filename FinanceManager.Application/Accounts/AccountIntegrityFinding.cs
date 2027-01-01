namespace FinanceManager.Application.Accounts;

/// <summary>
/// Integrity finding of a single account: the detected divergence between raw postings,
/// posting aggregates and the carried-forward balance. The fingerprint identifies the exact
/// finding so a repeated identical divergence is not reported more often than every 24 hours,
/// while a changed divergence is reported immediately.
/// </summary>
/// <param name="AccountId">Identifier of the affected account.</param>
/// <param name="AccountName">Name of the affected account at the time of the check.</param>
/// <param name="BalanceDifference">Difference between the raw posting sum and the carried-forward balance; null when a value could not be read.</param>
/// <param name="DivergingPeriodCount">Number of diverging aggregate period values.</param>
/// <param name="Fingerprint">Stable fingerprint of the exact finding for repetition detection.</param>
/// <value>Unveränderliche Beschreibung des Integritätsbefunds eines Kontos.</value>
public sealed record AccountIntegrityFinding(
    Guid AccountId,
    string AccountName,
    decimal? BalanceDifference,
    int DivergingPeriodCount,
    string Fingerprint);
