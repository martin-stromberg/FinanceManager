using FinanceManager.Application;
using FinanceManager.Application.Backups;
using Microsoft.Extensions.Localization;
using System.Text.Json;

namespace FinanceManager.Web.Services
{
    /// <summary>
    /// Background task executor that applies a previously created backup to the database.
    /// The executor reads a JSON payload containing a <c>BackupId</c> and an optional <c>ReplaceExisting</c> flag
    /// and uses <see cref="IBackupService"/> to apply the backup. Progress is reported via the provided <see cref="BackgroundTaskContext"/>.
    /// </summary>
    public sealed class BackupRestoreTaskExecutor : IBackgroundTaskExecutor
    {
        /// <summary>
        /// The <see cref="BackgroundTaskType"/> handled by this executor.
        /// </summary>
        public BackgroundTaskType Type => BackgroundTaskType.BackupRestore;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BackupRestoreTaskExecutor> _logger;
        private readonly IStringLocalizer _localizer;
        private readonly IStringLocalizer<Pages> _pagesLocalizer;

        /// <summary>
        /// Payload shape expected by the executor when enqueued: JSON object with <c>BackupId</c> (GUID), <c>Confirmed</c> and <c>ExpectedFileName</c>.
        /// </summary>
        /// <param name="BackupId">Identifier of the backup to restore.</param>
        /// <param name="Confirmed">Server-side marker set only after the controller verified the file-name confirmation.</param>
        /// <param name="ExpectedFileName">The backup file name that was confirmed before enqueue.</param>
        /// <returns>The result.</returns>
        private sealed record RestorePayload(Guid BackupId, bool Confirmed, string? ExpectedFileName);

        /// <summary>
        /// Initializes a new instance of <see cref="BackupRestoreTaskExecutor"/>.
        /// </summary>
        /// <param name="scopeFactory">Factory to create a service scope used to resolve scoped services during execution.</param>
        /// <param name="logger">Logger instance for the executor.</param>
        /// <param name="localizer">Localizer used to produce localized progress messages. Must be typed on the executor
        /// itself because the <c>BR_*</c> progress texts live in the executor resource file
        /// (<c>Resources/Services/BackupRestoreTaskExecutor.*.resx</c>), not in the Pages resources.</param>
        /// <param name="pagesLocalizer">Pages localizer used only to resolve machine-readable error codes
        /// (for example <c>Err_Backup_RestoreInterruptedAfterImport</c>) whose localized texts are kept centrally
        /// in the Pages resources because the Blazor client resolves the same codes there.</param>
        public BackupRestoreTaskExecutor(IServiceScopeFactory scopeFactory, ILogger<BackupRestoreTaskExecutor> logger, IStringLocalizer<BackupRestoreTaskExecutor> localizer, IStringLocalizer<Pages> pagesLocalizer)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _localizer = localizer;
            _pagesLocalizer = pagesLocalizer;
        }

        /// <summary>
        /// Executes the backup restore task. The task <paramref name="context"/> must contain a JSON payload with a <c>BackupId</c> (GUID)
        /// and optional <c>ReplaceExisting</c> boolean. Progress updates are reported through the <paramref name="context"/>.
        /// </summary>
        /// <param name="context">Context object that contains task metadata, payload and progress reporting helpers.</param>
        /// <param name="ct">Cancellation token that may be used to cancel the operation.</param>
        /// <returns>A task that completes when the restore has finished.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the task payload is missing or invalid, or when the backup apply operation fails.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the provided <paramref name="ct"/>.</exception>
        /// <exception cref="System.Exception">Propagates exceptions from underlying services (logged and reported) when unexpected errors occur.</exception>
        public async Task ExecuteAsync(BackgroundTaskContext context, CancellationToken ct)
        {
            if (context.Payload is not string raw || string.IsNullOrWhiteSpace(raw))
            {
                context.ReportProgress(0, 1, _localizer["BR_NoBackupId"], 0, 1);
                throw new InvalidOperationException("BackupId payload required");
            }
            Guid backupId;
            bool confirmed;
            string? expectedFileName;
            try
            {
                using var doc = JsonDocument.Parse(raw);
                backupId = doc.RootElement.GetProperty("BackupId").GetGuid();
                confirmed = doc.RootElement.TryGetProperty("Confirmed", out var confirmedEl) && confirmedEl.GetBoolean();
                expectedFileName = doc.RootElement.TryGetProperty("ExpectedFileName", out var expectedEl) ? expectedEl.GetString() : null;
            }
            catch (Exception ex)
            {
                context.ReportProgress(0, 1, _localizer["BR_InvalidPayload"], 0, 1);
                throw new InvalidOperationException("Invalid backup restore payload", ex);
            }

            if (!confirmed || string.IsNullOrWhiteSpace(expectedFileName))
            {
                context.ReportProgress(0, 1, _localizer["BR_InvalidPayload"], 0, 1);
                throw new InvalidOperationException("Backup restore confirmation payload required");
            }

            using var scope = _scopeFactory.CreateScope();
            var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();
            var taskManager = scope.ServiceProvider.GetRequiredService<IBackgroundTaskManager>();

            context.ReportProgress(0, 0, _localizer["BR_Start"], 0, 0);
            try
            {
                var result = await backupService.ApplyAsync(context.UserId, backupId, expectedFileName, confirmationAlreadyValidated: true, (desc, step, stepTotal, subStep, subTotal) =>
                {
                    var info = taskManager.Get(context.TaskId);
                    if (info != null)
                    {
                        var updated = info with
                        {
                            Processed = step + 1,
                            Total = stepTotal + 1,
                            Message = string.IsNullOrWhiteSpace(desc) ? info.Message : desc,
                            Processed2 = subStep,
                            Total2 = subTotal,
                            Message2 = null
                        };
                        taskManager.UpdateTaskInfo(updated);
                    }
                }, ct);
                if (result.Status != BackupApplyStatus.Succeeded)
                {
                    // A machine-readable error code (e.g. the capture-incomplete restore abort)
                    // resolves to the localized, state-truthful user message; the technical
                    // diagnostic text remains only the fallback when no code or resource exists.
                    string? localizedByCode = null;
                    if (!string.IsNullOrWhiteSpace(result.ErrorCode))
                    {
                        var entry = _pagesLocalizer[result.ErrorCode];
                        if (!entry.ResourceNotFound)
                        {
                            localizedByCode = entry.Value;
                        }
                    }
                    var message = localizedByCode
                        ?? (string.IsNullOrWhiteSpace(result.Message) ? _localizer["BR_ApplyFailed"].Value : result.Message);
                    context.ReportProgress(0, 0, message, 0, 1);
                    throw new InvalidOperationException(message);
                }
                var finalInfo = taskManager.Get(context.TaskId);
                var finalProcessed = finalInfo?.Processed ?? 1;
                var finalTotal = finalInfo?.Total ?? finalProcessed;
                context.ReportProgress(finalProcessed, finalTotal, _localizer["BR_Completed"], 0, 0);
            }
            catch (OperationCanceledException)
            {
                context.ReportProgress(0, 0, _localizer["BR_Canceled"], 0, 0);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Backup restore failed for backup {BackupId}", backupId);
                context.ReportProgress(0, 0, ex.Message, 0, 1);
                throw;
            }
        }
    }
}
