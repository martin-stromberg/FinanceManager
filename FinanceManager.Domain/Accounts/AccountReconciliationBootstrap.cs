namespace FinanceManager.Domain.Accounts;

/// <summary>
/// Installation-wide marker controlling the one-time creation of account reconciliation runs.
/// Exactly one row with <c>Id = 1</c> exists, seeded by the EF migration that introduces the
/// reconciliation tables. The marker intentionally has no <c>OwnerUserId</c>: it is a global,
/// cross-user installation state (an explicitly required global data point), not user data,
/// and is therefore never exported into or imported from a user backup.
/// The seed values must never be changed later, because EF would then emit an
/// <c>UpdateData</c> operation resetting the marker of existing installations.
/// </summary>
public sealed class AccountReconciliationBootstrap
{
    /// <summary>
    /// Fixed key of the single marker row.
    /// </summary>
    public const int SingletonId = 1;

    private AccountReconciliationBootstrap() { }

    /// <summary>
    /// Creates the open marker row used by the migration seed.
    /// </summary>
    /// <returns>The result.</returns>
    public static AccountReconciliationBootstrap CreateOpen() => new AccountReconciliationBootstrap { Id = SingletonId };

    /// <summary>
    /// Fixed primary key; always <see cref="SingletonId"/>.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// UTC time when the bootstrap created the runs for all existing users; null while open.
    /// </summary>
    public DateTime? CompletedUtc { get; private set; }

    /// <summary>
    /// Number of reconciliation runs created by the bootstrap.
    /// </summary>
    public int RunCount { get; private set; }

    /// <summary>
    /// Marks the bootstrap as completed with the number of created runs. Idempotent when already completed.
    /// </summary>
    /// <param name="runCount">Number of runs created for existing users.</param>
    /// <returns>The result.</returns>
    public void Complete(int runCount)
    {
        if (CompletedUtc.HasValue)
        {
            return;
        }
        RunCount = runCount;
        CompletedUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// DTO carrying the serializable state of the marker for backup export purposes.
    /// Exported for operational completeness but deliberately never imported, because the marker is
    /// installation-wide and a user backup must not influence other users.
    /// </summary>
    /// <param name="Id">Fixed marker key.</param>
    /// <param name="CompletedUtc">Completion timestamp or null while open.</param>
    /// <param name="RunCount">Number of created runs.</param>
    /// <returns>The result.</returns>
    public sealed record AccountReconciliationBootstrapBackupDto(int Id, DateTime? CompletedUtc = null, int RunCount = 0);

    /// <summary>
    /// Creates a backup DTO representing the serializable state of this marker.
    /// </summary>
    /// <returns>The result.</returns>
    public AccountReconciliationBootstrapBackupDto ToBackupDto()
        => new AccountReconciliationBootstrapBackupDto(Id, CompletedUtc, RunCount);
}
