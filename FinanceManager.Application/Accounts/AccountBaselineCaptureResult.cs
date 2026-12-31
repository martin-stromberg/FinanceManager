namespace FinanceManager.Application.Accounts;

/// <summary>
/// Result of a baseline capture pass: which accounts have an unreadable balance and which
/// accounts have no computable target balance (e.g. because of an unreadable posting).
/// Callers use this to decide how rebuild, restore and reconciliation proceed for the
/// affected accounts.
/// </summary>
/// <param name="AccountsWithUnreadableBalance">Accounts whose carried-forward balance could not be read; evidence was stored.</param>
/// <param name="AccountsWithoutTarget">Accounts whose target balance could not be computed; no correction is possible for them.</param>
/// <param name="AccountsMissingCapture">Existing accounts that still have no protocol entry after the
/// bounded capture retries because sustained concurrent writes conflicted every capture attempt.
/// The multi-pass reconciliation tolerates this and captures the accounts in its next pass; the
/// single-shot callers (aggregate rebuild, backup restore) must instead abort before their first
/// mutation, because without durably stored evidence they may not change any data.</param>
/// <value>Ergebnisobjekt mit den drei Kontogruppen eines Baseline-Capture-Durchlaufs.</value>
public sealed record AccountBaselineCaptureResult(
    IReadOnlyList<Guid> AccountsWithUnreadableBalance,
    IReadOnlyList<Guid> AccountsWithoutTarget,
    IReadOnlyList<Guid> AccountsMissingCapture)
{
    /// <summary>
    /// Empty result: every account was captured with readable values.
    /// </summary>
    /// <value>Leeres Capture-Ergebnis ohne Konten mit unlesbaren oder fehlenden Werten.</value>
    public static readonly AccountBaselineCaptureResult Empty = new(Array.Empty<Guid>(), Array.Empty<Guid>(), Array.Empty<Guid>());
}
