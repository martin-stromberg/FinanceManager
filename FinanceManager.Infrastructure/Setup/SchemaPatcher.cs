using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Setup;

/// <summary>
/// Hosts idempotent post-migration tasks that run after EF Core migrations have been applied.
/// <para>
/// This class intentionally contains <b>no schema-changing SQL</b>. Schema evolution is exclusively
/// owned by EF Core migrations. Databases that cannot be migrated because they were created outside
/// the migration pipeline (historical <c>EnsureCreated()</c> databases) are handled by the controlled
/// recovery mechanism in <see cref="LegacySqliteDatabaseRecovery"/> instead of runtime patching.
/// </para>
/// Remaining tasks:
/// <list type="bullet">
/// <item><see cref="MigrateBackupStorageAsync"/>: moves legacy flat backup files into per-user directories (data/file migration, no schema change).</item>
/// <item>Enqueue of <c>RebuildAggregates</c> background tasks when no Valuta aggregates exist (long-running work that cannot run inside migrations).</item>
/// </list>
/// </summary>
public static class SchemaPatcher
{
    /// <summary>
    /// Runs the idempotent post-migration tasks. This is executed from ProgramExtensions after
    /// calling <c>db.Database.Migrate()</c>. It may enqueue background tasks to rebuild aggregates if needed.
    /// No schema-changing SQL is executed here; schema evolution is owned by EF Core migrations.
    /// </summary>
    /// <param name="serviceProvider">The service provider used to resolve required services.</param>
    /// <param name="db">The application database context.</param>
    /// <param name="logger">The logger for patch diagnostics.</param>
    public static void RunPostMigrationPatches(IServiceProvider serviceProvider, AppDbContext db, ILogger logger)
    {
        // Run synchronously but perform async DB operations internally
        RunPostMigrationPatchesAsync(serviceProvider, db, logger).GetAwaiter().GetResult();
    }

    private static async Task RunPostMigrationPatchesAsync(IServiceProvider serviceProvider, AppDbContext db, ILogger logger)
    {
        if (serviceProvider == null) return;
        try
        {
            // Post-migration task: move legacy flat backup files into the per-user backup directories.
            await MigrateBackupStorageAsync(serviceProvider, db, logger);

            // One-time reconciliation bootstrap. It deliberately does not depend on the task
            // manager: even in a minimal host the durable baseline must be attempted first. The
            // operation is non-fatal; the marker then stays open and the next start, rebuild or
            // restore retries it.
            try
            {
                var baselineService = serviceProvider.GetService(typeof(IAccountReconciliationBaselineService)) as IAccountReconciliationBaselineService;
                if (baselineService == null)
                {
                    logger.LogCritical("Account reconciliation baseline service is not registered; bootstrap cannot run.");
                }
                else
                {
                    await baselineService.EnsureBootstrapAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Account reconciliation bootstrap failed; startup continues and the next maintenance operation retries it.");
            }

            var taskManager = serviceProvider.GetService(typeof(IBackgroundTaskManager)) as IBackgroundTaskManager;
            if (taskManager == null)
            {
                logger.LogInformation("BackgroundTaskManager not available; skipping post-migration enqueue.");
                return;
            }

            await EnqueuePendingReconciliationsAsync(db, taskManager, logger);

            // Check whether PostingAggregates has Valuta aggregates already. If the column is not present
            // querying may throw (older DB without migration). In that case skip. The check must also
            // cover non-bank postings: the reconciliation itself creates bank Valuta rows, so their mere
            // existence must not suppress the rebuild of contact, savings-plan and security aggregates.
            bool hasAnyValuta = false;
            bool hasNonBankValuta = false;
            bool hasNonBankPostings = false;
            try
            {
                // If table empty or column absent this may throw for SQLite; catch below
                hasAnyValuta = await db.PostingAggregates.AsNoTracking().AnyAsync(a => a.DateKind != 0);
                hasNonBankValuta = await db.PostingAggregates.AsNoTracking().AnyAsync(a => a.DateKind != 0 && a.Kind != PostingKind.Bank);
                hasNonBankPostings = await db.Postings.AsNoTracking().AnyAsync(p => p.Kind != PostingKind.Bank);
            }
            catch (SqliteException ex)
            {
                logger.LogInformation(ex, "PostingAggregates.DateKind column not present or query failed; skipping enqueue.");
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Unable to query PostingAggregates for DateKind; skipping enqueue.");
                return;
            }

            var rebuildRequired = !hasAnyValuta || (hasNonBankPostings && !hasNonBankValuta);
            if (!rebuildRequired)
            {
                logger.LogInformation("Valuta aggregates appear to exist already; no rebuild enqueued.");
                return;
            }

            // Enqueue a rebuild task per user so background runner will rebuild aggregates including Valuta
            var userIds = await db.Users.AsNoTracking().Select(u => u.Id).ToListAsync();
            if (userIds.Count == 0)
            {
                logger.LogInformation("No users found; skipping aggregate rebuild enqueue.");
                return;
            }

            foreach (var uid in userIds)
            {
                try
                {
                    var info = taskManager.Enqueue(BackgroundTaskType.RebuildAggregates, uid, null, allowDuplicate: false);
                    logger.LogInformation("Enqueued RebuildAggregates task {TaskId} for user {UserId}", info.Id, uid);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to enqueue rebuild aggregates for user {UserId}", uid);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Post-migration patching failed");
        }
    }

    /// <summary>
    /// Enqueues one continuation task for every reconciliation run that is not completed.
    /// Failures are critical diagnostics but must not block startup.
    /// </summary>
    /// <param name="db">The application database context.</param>
    /// <param name="taskManager">The background task manager.</param>
    /// <param name="logger">The logger for diagnostics.</param>
    private static async Task EnqueuePendingReconciliationsAsync(AppDbContext db, IBackgroundTaskManager taskManager, ILogger logger)
    {
        try
        {
            var ownerIds = await db.AccountReconciliationRuns.AsNoTracking()
                .Where(r => r.Status != AccountReconciliationStatus.Completed)
                .Select(r => r.OwnerUserId)
                .ToListAsync();
            foreach (var ownerId in ownerIds)
            {
                try
                {
                    var info = taskManager.Enqueue(BackgroundTaskType.AccountReconciliation, ownerId, null, allowDuplicate: false);
                    logger.LogInformation("Enqueued AccountReconciliation task {TaskId} for user {UserId}", info.Id, ownerId);
                }
                catch (Exception ex)
                {
                    logger.LogCritical(ex, "Failed to enqueue account reconciliation for user {UserId}; startup continues.", ownerId);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Unable to enumerate open account reconciliation runs; startup continues.");
        }
    }

    /// <summary>
    /// Moves legacy backup files stored flat under the shared <c>backups</c> directory into the
    /// per-user subdirectory of their record's owner. Renames on collision and updates the
    /// record's <c>StoragePath</c> accordingly. Idempotent and non-fatal.
    /// </summary>
    /// <param name="serviceProvider">The service provider used to resolve the backup service.</param>
    /// <param name="db">The application database context.</param>
    /// <param name="logger">The logger for migration diagnostics.</param>
    private static async Task MigrateBackupStorageAsync(IServiceProvider serviceProvider, AppDbContext db, ILogger logger)
    {
        try
        {
            var env = serviceProvider.GetService(typeof(IHostEnvironment)) as IHostEnvironment;
            if (env == null || string.IsNullOrWhiteSpace(env.ContentRootPath))
            {
                return;
            }

            var backupsRoot = Path.Combine(env.ContentRootPath, "backups");
            if (!Directory.Exists(backupsRoot))
            {
                return;
            }

            var records = await db.Backups.ToListAsync();
            var changed = false;
            foreach (var record in records)
            {
                try
                {
                    var storagePath = record.StoragePath;
                    if (string.IsNullOrWhiteSpace(storagePath)
                        || !string.Equals(storagePath, Path.GetFileName(storagePath), StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var legacyPath = Path.Combine(backupsRoot, storagePath);
                    if (!File.Exists(legacyPath))
                    {
                        continue;
                    }

                    var userDir = Path.Combine(backupsRoot, record.OwnerUserId.ToString("N"));
                    Directory.CreateDirectory(userDir);

                    var targetName = storagePath;
                    var targetPath = Path.Combine(userDir, targetName);
                    if (File.Exists(targetPath))
                    {
                        targetName = $"{Path.GetFileNameWithoutExtension(storagePath)}-{Guid.NewGuid().ToString("N")[..8]}{Path.GetExtension(storagePath)}";
                        targetPath = Path.Combine(userDir, targetName);
                    }

                    File.Move(legacyPath, targetPath);
                    if (!string.Equals(targetName, storagePath, StringComparison.Ordinal))
                    {
                        record.StoragePath = targetName;
                        changed = true;
                    }

                    logger.LogInformation("Migrated backup file {StoragePath} for record {BackupId} into owner directory {OwnerUserId}", storagePath, record.Id, record.OwnerUserId);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to migrate backup file for record {BackupId}", record.Id);
                }
            }

            if (changed)
            {
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Backup storage migration failed; continuing startup");
        }
    }
}
