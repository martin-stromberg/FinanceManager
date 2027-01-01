using FinanceManager.Application;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Accounts;
using FinanceManager.Application.Attachments; // new
using FinanceManager.Application.Setup;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Budget;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings; // AggregatePeriod, PostingAggregate
using FinanceManager.Domain.Reports;
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Statements; // for StatementDraft
using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using static FinanceManager.Domain.Attachments.Attachment;

/// <summary>
/// Service that imports application setup and backup data into the database.
/// Supports multiple backup versions and maps legacy identifiers to newly created entities.
/// </summary>
public sealed class SetupImportService : ISetupImportService
{
    private readonly AppDbContext _db;
    private readonly IStatementDraftService _statementDraftService;
    private readonly IPostingAggregateService _aggregateService;
    private readonly IAttachmentService _attachments;
    private readonly IAccountReconciliationBaselineService _reconciliationBaselineService;
    private readonly IUserMaintenanceGate _maintenanceGate;
    private readonly ILogger<SetupImportService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupImportService"/> class.
    /// </summary>
    /// <param name="db">Application database context used to persist imported entities.</param>
    /// <param name="statementDraftService">Statement draft service used when creating drafts from legacy ledger exports.</param>
    /// <param name="aggregateService">Aggregate posting service used to rebuild posting aggregates after import.</param>
    /// <param name="attachments">Optional attachment service used to persist embedded files; when null a no-op implementation is used.</param>
    /// <param name="logger">Optional logger for progress and diagnostics.</param>
    /// <param name="reconciliationBaselineService">Optional baseline capture service. Productively the registered
    /// context-factory variant is injected by the restore wiring. Only without injection (direct construction
    /// outside dependency injection) a shared-context capture service on the same context is used, so no
    /// unprotected import path exists.</param>
    /// <param name="maintenanceGate">Optional process-wide maintenance gate. Without injection an instance-private gate is used; productive restores pass the shared singleton.</param>
    public SetupImportService(
        AppDbContext db,
        IStatementDraftService statementDraftService,
        IPostingAggregateService aggregateService,
        ILogger<SetupImportService> logger,
        IAttachmentService? attachments = null,
        IAccountReconciliationBaselineService? reconciliationBaselineService = null,
        IUserMaintenanceGate? maintenanceGate = null)
    {
        _db = db;
        _statementDraftService = statementDraftService;
        _aggregateService = aggregateService;
        _attachments = attachments ?? new NoopAttachmentService();
        _logger = logger;
        _reconciliationBaselineService = reconciliationBaselineService
            ?? new AccountReconciliationBaselineService(db, NullLogger<AccountReconciliationBaselineService>.Instance);
        _maintenanceGate = maintenanceGate ?? new UserMaintenanceGate();
    }

    private sealed class NoopAttachmentService : IAttachmentService
    {
        public Task<IReadOnlyList<AttachmentDto>> ListAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, int skip, int take, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AttachmentDto>>(Array.Empty<AttachmentDto>());

        public Task<IReadOnlyList<AttachmentDto>> ListAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, int skip, int take, Guid? categoryId, bool? isUrl, string? q, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AttachmentDto>>(Array.Empty<AttachmentDto>());

        public Task<int> CountAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, Guid? categoryId, bool? isUrl, string? q, CancellationToken ct)
            => Task.FromResult(0);

        public Task<AttachmentDto> UploadAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, Stream content, string fileName, string contentType, Guid? categoryId, CancellationToken ct)
            => Task.FromResult(new AttachmentDto(Guid.Empty, (short)kind, entityId, fileName, contentType ?? "application/octet-stream", 0L, categoryId, DateTime.UtcNow, false));

        // New overload with role to satisfy IAttachmentService
        public Task<AttachmentDto> UploadAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, Stream content, string fileName, string contentType, Guid? categoryId, AttachmentRole role, CancellationToken ct)
            => UploadAsync(ownerUserId, kind, entityId, content, fileName, contentType, categoryId, ct);

        public Task<AttachmentDto> CreateUrlAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, string url, string? fileName, Guid? categoryId, CancellationToken ct)
        {
            var name = string.IsNullOrWhiteSpace(fileName) ? url : fileName!;
            return Task.FromResult(new AttachmentDto(Guid.Empty, (short)kind, entityId, name, "text/uri-list", 0L, categoryId, DateTime.UtcNow, true));
        }

        public Task<AttachmentDto?> GetAsync(Guid ownerUserId, Guid attachmentId, CancellationToken ct)
            => Task.FromResult<AttachmentDto?>(null);

        public Task<(Stream Content, string FileName, string ContentType)?> DownloadAsync(Guid ownerUserId, Guid attachmentId, CancellationToken ct)
            => Task.FromResult<(Stream, string, string)?>(null);

        public Task<bool> DeleteAsync(Guid ownerUserId, Guid id, CancellationToken ct)
            => Task.FromResult(false);

        public Task<bool> UpdateCategoryAsync(Guid ownerUserId, Guid attachmentId, Guid? categoryId, CancellationToken ct)
            => Task.FromResult(false);

        public Task<bool> UpdateCoreAsync(Guid ownerUserId, Guid attachmentId, string? fileName, Guid? categoryId, CancellationToken ct)
            => Task.FromResult(false);

        public Task<int> ReassignAsync(AttachmentEntityKind fromKind, Guid fromId, AttachmentEntityKind toKind, Guid toId, Guid ownerUserId, CancellationToken ct)
            => Task.FromResult(0);

        public Task<AttachmentDto> CreateReferenceAsync(Guid ownerUserId, AttachmentEntityKind kind, Guid entityId, Guid masterAttachmentId, CancellationToken ct)
            => Task.FromResult(new AttachmentDto(Guid.Empty, (short)kind, entityId, "ref", "application/octet-stream", 0L, null, DateTime.UtcNow, false));

    }

    /// <summary>
    /// Progress information reported during import operations.
    /// </summary>
    public struct ImportProgress
    {
        /// <summary>
        /// Current main step index (1-based semantic).
        /// </summary>
        public int Step { get; set; }

        /// <summary>
        /// Total number of main steps.
        /// </summary>
        public int Total { get; set; }

        /// <summary>
        /// Current sub-step index within the current main step.
        /// </summary>
        public int SubStep { get; set; }

        /// <summary>
        /// Total number of sub-steps for the current main step.
        /// </summary>
        public int SubTotal { get; set; }

        /// <summary>
        /// Human readable description of the current step.
        /// </summary>
        public string StepDescription { get; internal set; }

        internal ImportProgress Inc()
        {
            Step++;
            InitSub(0);
            return this;
        }
        internal ImportProgress IncSub(int subTotal = 0)
        {
            if (subTotal > 0) SubTotal = subTotal;
            SubStep++;
            return this;
        }

        internal ImportProgress InitSub(int count)
        {
            SubTotal = count;
            SubStep = 0;
            return this;
        }

        internal ImportProgress SetDescription(string description)
        {
            StepDescription = description;
            return this;
        }
    }

    /// <summary>
    /// Event raised when import progress changes. Subscribers receive an <see cref="ImportProgress"/> instance.
    /// </summary>
    public event EventHandler<ImportProgress>? ProgressChanged;

    /// <summary>
    /// Imports a backup stream for the specified user.
    /// The backup format is newline-delimited NDJSON: first line contains metadata, remaining data contains JSON payload.
    /// Supports multiple backup versions; higher versions are preferred when available.
    /// </summary>
    /// <param name="userId">The owner user id for which data should be imported.</param>
    /// <param name="fileStream">Stream containing the backup data (will be read but not disposed by this method).</param>
    /// <param name="replaceExisting">When true, existing user data is cleared before importing.</param>
    /// <param name="ct">Cancellation token to cancel the import operation.</param>
    /// <returns>A task that completes when the import has finished.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the provided stream does not contain valid backup metadata or unsupported version.</exception>
    public async Task ImportAsync(Guid userId, Stream fileStream, bool replaceExisting, CancellationToken ct)
    {
        // Serialize the complete import against reconciliation and rebuilds of the same user.
        // The gate is intentionally not reentrant; the nested baseline capture does not acquire it.
        await using var maintenanceLease = await _maintenanceGate.AcquireAsync(userId, ct).ConfigureAwait(false);
        using var reader = new StreamReader(fileStream, Encoding.UTF8);

        // Erste Zeile: Metadaten-Objekt
        var metaLine = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(metaLine))
            throw new InvalidOperationException("Backup-Metadaten fehlen.");

        var meta = JsonSerializer.Deserialize<BackupMeta>(metaLine);
        if (meta == null || meta.Type != "Backup" || meta.Version < 2)
            throw new InvalidOperationException("Ungültiges Backup-Format.");
        var jsonData = await reader.ReadToEndAsync();
        switch (meta.Version)
        {
            case 3:
                await ImportVersion3(jsonData, userId, replaceExisting, ct);
                break;
        }
    }

    private async Task ImportVersion3(string jsonData, Guid userId, bool replaceExisting, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(jsonData);
        var root = doc.RootElement;

        var progress = new ImportProgress()
        {
            StepDescription = "",
            Step = 0,
            // Total must match the number of progress.Inc() calls below (currently 45);
            // the "Clearing user data" step only runs when replaceExisting is true.
            Total = 45 - (replaceExisting ? 0 : 1),
            SubStep = 0,
            SubTotal = 0
        };
        ProgressChanged?.Invoke(this, progress);

        // Capture every existing account before the import can overwrite balances or aggregates.
        // Without durable evidence the operation aborts here, before ClearUserDataAsync or any other
        // data change. This also covers merge imports because their final aggregate rebuild rewrites
        // existing aggregate rows too. Completeness is an enforceable contract: the capture retries
        // conflicted accounts in bounded rounds inside the call; whatever is still missing afterwards
        // means sustained concurrent writes on exactly those accounts, and the import must not mutate
        // anything without the evidence. The abort is safe because no mutation of the restore has run
        // yet — neither the restore marker nor any user data has been touched — and the caller may
        // simply retry the restore once the conflicting writes end.
        var preCapture = await _reconciliationBaselineService.EnsureCapturedAsync(userId, ct).ConfigureAwait(false);
        if (preCapture.AccountsMissingCapture.Count > 0)
        {
            throw new AccountBaselineCaptureIncompleteException(userId, preCapture.AccountsMissingCapture.Count, AccountBaselineCaptureAbortStage.BeforeDataChanges);
        }

        // Mark the restore before deletion/mutation. When the protocol is later replaced by the
        // backup, this timestamp is transferred to the imported open run; when the existing protocol
        // survives (old backup), it remains on the existing run. Completed runs are final and are not
        // mutated, but an open run imported over them still receives the local timestamp below.
        var currentRestoreStartedUtc = DateTime.UtcNow;
        var openExistingRun = await _db.AccountReconciliationRuns
            .SingleOrDefaultAsync(r => r.OwnerUserId == userId && r.Status != AccountReconciliationStatus.Completed, ct)
            .ConfigureAwait(false);
        if (openExistingRun != null)
        {
            openExistingRun.SetRestoreStarted();
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
            currentRestoreStartedUtc = openExistingRun.RestoreStartedUtc ?? currentRestoreStartedUtc;
            // Detach the protocol row after storing the marker. CaptureRestoredAsync intentionally
            // clears the marker through a separate short-lived context in the productive path; a stale
            // tracked row in this long import context must not write the old value back later.
            _db.Entry(openExistingRun).State = EntityState.Detached;
        }

        if (replaceExisting)
        {
            ProgressChanged?.Invoke(this, progress.SetDescription("Clearing user data"));
            await _db.ClearUserDataAsync(userId, (step, count) =>
            {
                progress.SubStep = step;
                progress.SubTotal = count;
                ProgressChanged?.Invoke(this, progress);
            }, ct);
            await _db.SaveChangesAsync(ct);
            ProgressChanged?.Invoke(this, progress.Inc());
        }

        // Maps from backup Id -> new Id
        var contactCatMap = new Dictionary<Guid, Guid>();
        var contactMap = new Dictionary<Guid, Guid>();
        var aliasMap = new Dictionary<Guid, Guid>();
        var securityCatMap = new Dictionary<Guid, Guid>();
        var securityMap = new Dictionary<Guid, Guid>();
        var securityPricesMap = new Dictionary<Guid, Guid>();
        var savingsCatMap = new Dictionary<Guid, Guid>();
        var savingsMap = new Dictionary<Guid, Guid>();
        var accountMap = new Dictionary<Guid, Guid>();
        var draftMap = new Dictionary<Guid, Guid>();
        var draftEntryMap = new Dictionary<Guid, Guid>();
        var postingMap = new Dictionary<Guid, Guid>();
        // Statement-entry id remapping for Posting.SourceId: postings created from statement entries
        // carry the entry id as their source reference — after the restore the entry has a new id and the
        // reference must follow it, exactly like the posting-to-posting references. Ids of entries that
        // exist in the backup but could not be imported (duplicate RawHash, unmappable import) count as
        // unresolvable: the reference is reset to a non-referential id instead of keeping the dangling
        // backup id (the null-equivalent — SourceId is a required, non-empty value on postings).
        var statementEntryIdMap = new Dictionary<Guid, Guid>();
        var backupStatementEntryIds = new HashSet<Guid>();
        // Same remapping contract for statement draft entries: productively, postings booked from a
        // statement draft carry the StatementDraftEntry id as their SourceId, so the reference must
        // follow the restored draft entry. Backup draft entry ids that could not be imported count as
        // unresolvable and are reset to a non-referential id just like unresolvable statement entries.
        var backupDraftEntryIds = new HashSet<Guid>();
        var favoriteMap = new Dictionary<Guid, Guid>();
        var reportMap = new Dictionary<Guid, Guid>();
        var attachmentCatMap = new Dictionary<Guid, Guid>();
        var budgetCategoryMap = new Dictionary<Guid, Guid>();
        var budgetPurposeMap = new Dictionary<Guid, Guid>();
        var statementImportMap = new Dictionary<Guid, Guid>();

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        // ContactCategories
        ProgressChanged?.Invoke(this, progress.SetDescription("Contact Categories"));
        if (root.TryGetProperty("ContactCategories", out var contactCategories) && contactCategories.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.ContactCategory.ContactCategoryBackupDto>>(contactCategories.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.ContactCategory.ContactCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: ContactCategory create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                if (string.IsNullOrWhiteSpace(dto.Name)) { progress.IncSub(); continue; }
                var entity = new ContactCategory(userId, dto.Name);
                _db.ContactCategories.Add(entity);
                await _db.SaveChangesAsync(ct);
                contactCatMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Contacts
        ProgressChanged?.Invoke(this, progress.SetDescription("Contacts"));
        if (root.TryGetProperty("Contacts", out var contacts) && contacts.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.Contact.ContactBackupDto>>(contacts.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.Contact.ContactBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: Contact create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                var categoryId = dto.CategoryId.HasValue && contactCatMap.TryGetValue(dto.CategoryId.Value, out var m) ? m : (Guid?)null;
                var entity = new Contact(userId, dto.Name, dto.Type, categoryId, dto.Description, dto.IsPaymentIntermediary);
                if (entity.Type == ContactType.Self)
                {
                    var existing = await _db.Contacts.FirstOrDefaultAsync(ec => ec.Type == ContactType.Self && ec.OwnerUserId == userId);
                    if (existing is null)
                        _db.Contacts.Add(entity);
                    else
                    {
                        existing.SetCategory(entity.CategoryId);
                        existing.Rename(entity.Name);
                        existing.SetPaymentIntermediary(entity.IsPaymentIntermediary);
                        existing.SetDescription(entity.Description);
                        entity = existing;
                    }
                }
                else
                    _db.Contacts.Add(entity);
                await _db.SaveChangesAsync(ct);
                contactMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // AliasNames
        ProgressChanged?.Invoke(this, progress.SetDescription("Contact Alias Names"));
        if (root.TryGetProperty("AliasNames", out var aliases) && aliases.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.AliasName.AliasNameBackupDto>>(aliases.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.AliasName.AliasNameBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: AliasName create - BackupId={BackupId}, Pattern={Pattern}, ContactOldId={ContactId}", dto.Id, dto.Pattern, dto.ContactId);
                if (!contactMap.TryGetValue(dto.ContactId, out var mappedContact)) { ProgressChanged?.Invoke(this, progress.IncSub()); continue; }
                var entity = new AliasName(mappedContact, dto.Pattern);
                _db.AliasNames.Add(entity);
                await _db.SaveChangesAsync(ct);
                aliasMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SecurityCategories
        ProgressChanged?.Invoke(this, progress.SetDescription("Security Categories"));
        if (root.TryGetProperty("SecurityCategories", out var secCats) && secCats.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.SecurityCategory.SecurityCategoryBackupDto>>(secCats.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.SecurityCategory.SecurityCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: SecurityCategory create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                var entity = new SecurityCategory(userId, dto.Name);
                _db.SecurityCategories.Add(entity);
                await _db.SaveChangesAsync(ct);
                securityCatMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Securities
        ProgressChanged?.Invoke(this, progress.SetDescription("Securities"));
        if (root.TryGetProperty("Securities", out var secs) && secs.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.Security.SecurityBackupDto>>(secs.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.Security.SecurityBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: Security create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                Guid? categoryId = null;
                if (dto.CategoryId.HasValue && securityCatMap.TryGetValue(dto.CategoryId.Value, out var mapped)) categoryId = mapped;
                var entity = new Security(userId, dto.Name, dto.Identifier, dto.Description, dto.AlphaVantageCode, dto.CurrencyCode, categoryId);
                _db.Securities.Add(entity);
                await _db.SaveChangesAsync(ct);
                securityMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SecurityPrices
        ProgressChanged?.Invoke(this, progress.SetDescription("Security Prices"));
        if (root.TryGetProperty("SecurityPrices", out var prices) && prices.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.SecurityPrice.SecurityPriceBackupDto>>(prices.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.SecurityPrice.SecurityPriceBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: SecurityPrice create - BackupId={BackupId}, SecurityId={SecurityId}, Date={Date}", dto.Id, dto.SecurityId, dto.Date);
                if (!securityMap.TryGetValue(dto.SecurityId, out var mappedSid)) { ProgressChanged?.Invoke(this, progress.IncSub()); continue; }
                var entity = new SecurityPrice(mappedSid, dto.Date, dto.Close);
                _db.SecurityPrices.Add(entity);
                await _db.SaveChangesAsync(ct);
                securityPricesMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SavingsPlanCategories
        ProgressChanged?.Invoke(this, progress.SetDescription("Savings Plan Categories"));
        if (root.TryGetProperty("SavingsPlanCategories", out var spCats) && spCats.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Savings.SavingsPlanCategory.SavingsPlanCategoryBackupDto>>(spCats.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Savings.SavingsPlanCategory.SavingsPlanCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: SavingsPlanCategory create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                var entity = new SavingsPlanCategory(userId, dto.Name);
                _db.SavingsPlanCategories.Add(entity);
                await _db.SaveChangesAsync(ct);
                savingsCatMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SavingsPlans
        ProgressChanged?.Invoke(this, progress.SetDescription("Savings Plans"));
        if (root.TryGetProperty("SavingsPlans", out var sps) && sps.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Savings.SavingsPlan.SavingsPlanBackupDto>>(sps.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Savings.SavingsPlan.SavingsPlanBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: SavingsPlan create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                Guid? categoryId = null;
                if (dto.CategoryId.HasValue && savingsCatMap.TryGetValue(dto.CategoryId.Value, out var mapped)) categoryId = mapped;
                var entity = new SavingsPlan(userId, dto.Name, dto.Type, dto.TargetAmount, dto.TargetDate, dto.Interval, categoryId);
                if (!string.IsNullOrWhiteSpace(dto.ContractNumber)) entity.SetContractNumber(dto.ContractNumber);
                _db.SavingsPlans.Add(entity);
                await _db.SaveChangesAsync(ct);
                savingsMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Accounts
        ProgressChanged?.Invoke(this, progress.SetDescription("Bank Accounts"));
        if (root.TryGetProperty("Accounts", out var accounts) && accounts.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Accounts.Account.AccountBackupDto>>(accounts.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Accounts.Account.AccountBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: Account create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                var bankContactOld = dto.BankContactId;
                Guid mappedBankContact;
                if (!bankContactOld.Equals(Guid.Empty) && contactMap.TryGetValue(bankContactOld, out var mbc)) mappedBankContact = mbc;
                else
                {
                    var bank = new Contact(userId, dto.Name, ContactType.Bank, null);
                    _db.Contacts.Add(bank);
                    await _db.SaveChangesAsync(ct);
                    mappedBankContact = bank.Id;
                }
                var entity = new Account(userId, dto.Type, dto.Name, dto.Iban, mappedBankContact);
                // Persist the backup balance already at creation time. If the restore is interrupted
                // later, the account must never appear with a misleading balance of zero; the later
                // AssignBackupDto step still applies the exact same value together with the metadata.
                entity.AdjustBalance(dto.CurrentBalance);
                _db.Accounts.Add(entity);
                await _db.SaveChangesAsync(ct);
                accountMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SavingsPlanAccountLinks (optional section - backups predating the feature omit it)
        ProgressChanged?.Invoke(this, progress.SetDescription("Savings Plan Account Links"));
        if (root.TryGetProperty("SavingsPlanAccountLinks", out var spLinks) && spLinks.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<SavingsPlanAccountLink.SavingsPlanAccountLinkBackupDto>>(spLinks.GetRawText(), jsonOptions) ?? new List<SavingsPlanAccountLink.SavingsPlanAccountLinkBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                // Skip links whose plan or account did not survive the id remapping.
                if (!savingsMap.TryGetValue(dto.SavingsPlanId, out var mappedPlan)
                    || !accountMap.TryGetValue(dto.AccountId, out var mappedAccount))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new SavingsPlanAccountLink(mappedPlan, mappedAccount, userId);
                _db.SavingsPlanAccountLinks.Add(entity);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // AccountLinkedIbans (optional section - backups predating the feature omit it)
        ProgressChanged?.Invoke(this, progress.SetDescription("Account Linked Ibans"));
        if (root.TryGetProperty("AccountLinkedIbans", out var linkedIbansEl) && linkedIbansEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<AccountLinkedIban.AccountLinkedIbanBackupDto>>(linkedIbansEl.GetRawText(), jsonOptions) ?? new List<AccountLinkedIban.AccountLinkedIbanBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: AccountLinkedIban create - BackupId={BackupId}, AccountId={AccountId}", dto.Id, dto.AccountId);
                // Skip linked ibans whose account did not survive the id remapping (FK target required).
                if (!accountMap.TryGetValue(dto.AccountId, out var mappedAccountId))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var iban = dto.Iban?.Trim();
                // (AccountId, Iban) is a unique index - tolerate duplicates to keep the import resilient.
                if (string.IsNullOrWhiteSpace(iban)
                    || await _db.AccountLinkedIbans.AnyAsync(l => l.AccountId == mappedAccountId && l.Iban == iban, ct))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new AccountLinkedIban(mappedAccountId, iban);
                entity.AssignBackupDto(dto with { AccountId = mappedAccountId });
                _db.AccountLinkedIbans.Add(entity);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // AccountPostingRules (optional section - backups predating the feature omit it)
        ProgressChanged?.Invoke(this, progress.SetDescription("Account Posting Rules"));
        if (root.TryGetProperty("AccountPostingRules", out var postingRulesEl) && postingRulesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<AccountPostingRule.AccountPostingRuleBackupDto>>(postingRulesEl.GetRawText(), jsonOptions) ?? new List<AccountPostingRule.AccountPostingRuleBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            // (AccountId, Field, Pattern) identifies a rule - tolerate duplicates within the payload
            // and against existing rows to keep the import resilient.
            var importedRuleKeys = new HashSet<(Guid AccountId, FinanceManager.Shared.Dtos.Accounts.PostingRuleField Field, string Pattern)>();
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: AccountPostingRule create - BackupId={BackupId}, AccountId={AccountId}", dto.Id, dto.AccountId);
                // Skip rules whose account did not survive the id remapping (FK target required).
                if (!accountMap.TryGetValue(dto.AccountId, out var mappedRuleAccountId))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var pattern = dto.Pattern?.Trim();
                if (string.IsNullOrWhiteSpace(pattern)
                    || !importedRuleKeys.Add((mappedRuleAccountId, dto.Field, pattern))
                    || await _db.AccountPostingRules.AnyAsync(r => r.AccountId == mappedRuleAccountId && r.Field == dto.Field && r.Pattern == pattern, ct))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new AccountPostingRule(mappedRuleAccountId, dto.Field, pattern, dto.PostingType, dto.OrderIndex);
                entity.AssignBackupDto(dto with { AccountId = mappedRuleAccountId });
                _db.AccountPostingRules.Add(entity);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // StatementImports
        ProgressChanged?.Invoke(this, progress.SetDescription("Statement Imports"));
        if (root.TryGetProperty("StatementImports", out var stmtImportsEl) && stmtImportsEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementImport.StatementImportBackupDto>>(stmtImportsEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementImport.StatementImportBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: StatementImport create - BackupId={BackupId}, OriginalFileName={OriginalFileName}", dto.Id, dto.OriginalFileName);
                // Imports without a remappable account would be invisible (visibility runs via account ownership).
                if (!accountMap.TryGetValue(dto.AccountId, out var mappedAccountId) || string.IsNullOrWhiteSpace(dto.OriginalFileName))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                // No unique index on (AccountId, OriginalFileName, ImportedAtUtc) - tolerate duplicates
                // so a merge import (replaceExisting: false) stays resilient.
                if (await _db.StatementImports.AnyAsync(i => i.AccountId == mappedAccountId && i.OriginalFileName == dto.OriginalFileName && i.ImportedAtUtc == dto.ImportedAtUtc, ct))
                {
                    _logger.LogWarning("ImportVersion3: StatementImport skipped - duplicate (AccountId={AccountId}, OriginalFileName={OriginalFileName}, ImportedAtUtc={ImportedAtUtc}) (BackupId={BackupId})", mappedAccountId, dto.OriginalFileName, dto.ImportedAtUtc, dto.Id);
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new StatementImport(mappedAccountId, dto.Format, dto.OriginalFileName);
                entity.AssignBackupDto(dto with { AccountId = mappedAccountId });
                _db.StatementImports.Add(entity);
                await _db.SaveChangesAsync(ct);
                statementImportMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // AccountShares
        ProgressChanged?.Invoke(this, progress.SetDescription("Account Shares"));
        if (root.TryGetProperty("AccountShares", out var accSharesEl) && accSharesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Accounts.AccountShare.AccountShareBackupDto>>(accSharesEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Accounts.AccountShare.AccountShareBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: AccountShare create - BackupId={BackupId}, AccountId={AccountId}, UserId={UserId}", dto.Id, dto.AccountId, dto.UserId);
                // Remap the account id when the account belongs to this backup; keep the original
                // id otherwise (no FK on AccountId/UserId - shares on foreign accounts or for
                // users unknown to this instance stay valid on the same instance and must not be lost).
                var accountId = accountMap.TryGetValue(dto.AccountId, out var mappedAccountId) ? mappedAccountId : dto.AccountId;
                if (accountId == Guid.Empty || dto.UserId == Guid.Empty)
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                // No unique index on (AccountId, UserId) - tolerate duplicates so a merge import
                // (replaceExisting: false) stays resilient.
                if (await _db.AccountShares.AnyAsync(s => s.AccountId == accountId && s.UserId == dto.UserId, ct))
                {
                    _logger.LogWarning("ImportVersion3: AccountShare skipped - duplicate (AccountId={AccountId}, UserId={UserId}) (BackupId={BackupId})", accountId, dto.UserId, dto.Id);
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new AccountShare(accountId, dto.UserId, dto.Role);
                entity.AssignBackupDto(dto with { AccountId = accountId });
                _db.AccountShares.Add(entity);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // BudgetCategories
        ProgressChanged?.Invoke(this, progress.SetDescription("Budget Categories"));
        if (root.TryGetProperty("BudgetCategories", out var budgetCategoriesEl) && budgetCategoriesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Budget.BudgetCategory.BudgetCategoryBackupDto>>(budgetCategoriesEl.GetRawText(), jsonOptions)
                ?? new List<FinanceManager.Domain.Budget.BudgetCategory.BudgetCategoryBackupDto>();

            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                if (string.IsNullOrWhiteSpace(dto.Name))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }

                var entity = new BudgetCategory(userId, dto.Name);
                _db.BudgetCategories.Add(entity);
                await _db.SaveChangesAsync(ct);
                budgetCategoryMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // BudgetPurposes
        ProgressChanged?.Invoke(this, progress.SetDescription("Budget Purposes"));
        if (root.TryGetProperty("BudgetPurposes", out var budgetPurposesEl) && budgetPurposesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Budget.BudgetPurpose.BudgetPurposeBackupDto>>(budgetPurposesEl.GetRawText(), jsonOptions)
                ?? new List<FinanceManager.Domain.Budget.BudgetPurpose.BudgetPurposeBackupDto>();

            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var mappedSourceId = dto.SourceId;
                mappedSourceId = dto.SourceType switch
                {
                    BudgetSourceType.Contact when contactMap.TryGetValue(dto.SourceId, out var mc) => mc,
                    BudgetSourceType.ContactGroup when contactCatMap.TryGetValue(dto.SourceId, out var mg) => mg,
                    BudgetSourceType.SavingsPlan when savingsMap.TryGetValue(dto.SourceId, out var ms) => ms,
                    _ => mappedSourceId
                };

                Guid? mappedCategoryId = null;
                if (dto.BudgetCategoryId.HasValue && budgetCategoryMap.TryGetValue(dto.BudgetCategoryId.Value, out var mappedCat))
                {
                    mappedCategoryId = mappedCat;
                }

                var entity = new BudgetPurpose(userId, dto.Name, dto.SourceType, mappedSourceId, dto.Description, dto.ValuationType);
                entity.SetCategory(mappedCategoryId);

                _db.BudgetPurposes.Add(entity);
                await _db.SaveChangesAsync(ct);
                budgetPurposeMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // BudgetRules
        ProgressChanged?.Invoke(this, progress.SetDescription("Budget Rules"));
        if (root.TryGetProperty("BudgetRules", out var budgetRulesEl) && budgetRulesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Budget.BudgetRule.BudgetRuleBackupDto>>(budgetRulesEl.GetRawText(), jsonOptions)
                ?? new List<FinanceManager.Domain.Budget.BudgetRule.BudgetRuleBackupDto>();

            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                Guid? mappedPurposeId = null;
                Guid? mappedCategoryId = null;

                if (dto.BudgetPurposeId.HasValue && dto.BudgetPurposeId.Value != Guid.Empty)
                {
                    if (!budgetPurposeMap.TryGetValue(dto.BudgetPurposeId.Value, out var mp))
                    {
                        ProgressChanged?.Invoke(this, progress.IncSub());
                        continue;
                    }
                    mappedPurposeId = mp;
                }
                else if (dto.BudgetCategoryId.HasValue && dto.BudgetCategoryId.Value != Guid.Empty)
                {
                    if (!budgetCategoryMap.TryGetValue(dto.BudgetCategoryId.Value, out var mc))
                    {
                        ProgressChanged?.Invoke(this, progress.IncSub());
                        continue;
                    }
                    mappedCategoryId = mc;
                }
                else
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }

                var entity = new BudgetRule(userId, mappedPurposeId, mappedCategoryId, dto.Amount, dto.Interval, dto.StartDate, dto.EndDate, dto.CustomIntervalMonths);
                try
                {
                    // Old or manipulated backups may carry an invalid regex pattern - import the rule without it.
                    entity.SetPurposePattern(dto.PurposePattern, dto.PurposePatternIsRegex);
                }
                catch (ArgumentException ex)
                {
                    _logger.LogWarning("ImportVersion3: BudgetRule {BudgetRuleId} imported without purpose pattern: {Message}", dto.Id, ex.Message);
                }
                _db.BudgetRules.Add(entity);
                await _db.SaveChangesAsync(ct);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // BudgetOverrides
        ProgressChanged?.Invoke(this, progress.SetDescription("Budget Overrides"));
        if (root.TryGetProperty("BudgetOverrides", out var budgetOverridesEl) && budgetOverridesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Budget.BudgetOverride.BudgetOverrideBackupDto>>(budgetOverridesEl.GetRawText(), jsonOptions)
                ?? new List<FinanceManager.Domain.Budget.BudgetOverride.BudgetOverrideBackupDto>();

            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                if (!budgetPurposeMap.TryGetValue(dto.BudgetPurposeId, out var mappedPurposeId))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }

                var period = new BudgetPeriodKey(dto.PeriodYear, dto.PeriodMonth);
                var entity = new BudgetOverride(userId, mappedPurposeId, period, dto.Amount);
                _db.BudgetOverrides.Add(entity);
                await _db.SaveChangesAsync(ct);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Postings
        var postingCount = 0;
        ProgressChanged?.Invoke(this, progress.SetDescription("Postings"));
        Dictionary<Guid, Posting> postingMapCollection = new Dictionary<Guid, Posting>();
        // GroupIds are remapped per import just like every entity id: identical backups imported by
        // different users (or twice by the same user) must not form cross-import posting groups,
        // because a group is always reversed as a whole.
        var postingGroupIdMap = new Dictionary<Guid, Guid>();
        if (root.TryGetProperty("Postings", out var postArr) && postArr.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Postings.Posting.PostingBackupDto>>(postArr.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Postings.Posting.PostingBackupDto>();
            postingCount = list.Count;
            ProgressChanged?.Invoke(this, progress.InitSub(postingCount));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: Posting create - BackupId={BackupId}, BookingDate={BookingDate}, Amount={Amount}", dto.Id, dto.BookingDate, dto.Amount);
                Guid? accountId = dto.AccountId.HasValue && accountMap.TryGetValue(dto.AccountId.Value, out var a) ? a : null;
                Guid? contactId = dto.ContactId.HasValue && contactMap.TryGetValue(dto.ContactId.Value, out var c) ? c : null;
                Guid? savingsPlanId = dto.SavingsPlanId.HasValue && savingsMap.TryGetValue(dto.SavingsPlanId.Value, out var s) ? s : null;
                Guid? securityId = dto.SecurityId.HasValue && securityMap.TryGetValue(dto.SecurityId.Value, out var sd) ? sd : null;
                if (accountId is null && contactId is null && savingsPlanId is null && securityId is null)
                {
                    _logger.LogWarning("ImportVersion3: Posting skipped - BackupId={BackupId}, no remappable target reference", dto.Id);
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var entity = new FinanceManager.Domain.Postings.Posting(
                    dto.SourceId,
                    dto.Kind,
                    accountId,
                    contactId,
                    savingsPlanId,
                    securityId,
                    dto.BookingDate,
                    dto.Amount,
                    dto.Subject,
                    dto.RecipientName,
                    dto.Description,
                    dto.SecuritySubType,
                    dto.Quantity);
                if (dto.GroupId.HasValue && dto.GroupId != Guid.Empty)
                {
                    if (!postingGroupIdMap.TryGetValue(dto.GroupId.Value, out var mappedGroupId))
                    {
                        mappedGroupId = Guid.NewGuid();
                        postingGroupIdMap[dto.GroupId.Value] = mappedGroupId;
                    }
                    entity.SetGroup(mappedGroupId);
                }
                if (dto.SavingsPlanSubType.HasValue) entity.SetSavingsPlanSubType(dto.SavingsPlanSubType.Value);
                _db.Postings.Add(entity);
                postingMapCollection.Add(dto.Id, entity);
                if (progress.SubStep % 100 == 0)
                {
                    await _db.SaveChangesAsync(ct);
                    foreach (var kvp in postingMapCollection)
                        postingMap[kvp.Key] = kvp.Value.Id;
                    postingMapCollection.Clear();
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
            foreach (var kvp in postingMapCollection)
                postingMap[kvp.Key] = kvp.Value.Id;
            postingMapCollection.Clear();
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // StatementEntries
        ProgressChanged?.Invoke(this, progress.SetDescription("Statement Entries"));
        if (root.TryGetProperty("StatementEntries", out var stmtEntriesEl) && stmtEntriesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementEntry.StatementEntryBackupDto>>(stmtEntriesEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementEntry.StatementEntryBackupDto>();
            foreach (var dto in list)
            {
                backupStatementEntryIds.Add(dto.Id);
            }
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: StatementEntry create - BackupId={BackupId}, BookingDate={BookingDate}, Amount={Amount}", dto.Id, dto.BookingDate, dto.Amount);
                if (!statementImportMap.TryGetValue(dto.StatementImportId, out var mappedImportId)
                    || string.IsNullOrWhiteSpace(dto.Subject)
                    || string.IsNullOrWhiteSpace(dto.RawHash))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                // RawHash has a global unique index - tolerate duplicates so a merge import
                // (replaceExisting: false) stays resilient. A duplicate is not automatically
                // unresolvable: when the existing, fachlich identical entry belongs to the importing
                // user (owner path StatementEntry → StatementImport → Account.OwnerUserId), the backup
                // id is mapped onto that existing target row, so statement-backed postings keep their
                // entry reference across the merge. Foreign or not fully resolvable duplicates stay
                // unresolvable — merging across tenants is never allowed — and their posting SourceId
                // is reset to a non-referential id in the apply pass.
                if (await _db.StatementEntries.AnyAsync(e => e.RawHash == dto.RawHash, ct))
                {
                    var existingDuplicate = await (
                        from existing in _db.StatementEntries
                        where existing.RawHash == dto.RawHash
                        join import in _db.StatementImports on existing.StatementImportId equals import.Id
                        join account in _db.Accounts on import.AccountId equals account.Id
                        select new { EntryId = existing.Id, account.OwnerUserId }).FirstOrDefaultAsync(ct);
                    if (existingDuplicate != null && existingDuplicate.OwnerUserId == userId)
                    {
                        statementEntryIdMap[dto.Id] = existingDuplicate.EntryId;
                        _logger.LogInformation("ImportVersion3: StatementEntry merged - duplicate RawHash {RawHash} maps to existing own entry {ExistingId} (BackupId={BackupId})", dto.RawHash, existingDuplicate.EntryId, dto.Id);
                    }
                    else
                    {
                        _logger.LogWarning("ImportVersion3: StatementEntry skipped - duplicate RawHash {RawHash} (BackupId={BackupId})", dto.RawHash, dto.Id);
                    }
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                Guid? contactId = dto.ContactId.HasValue && contactMap.TryGetValue(dto.ContactId.Value, out var mc) ? mc : null;
                Guid? savingsPlanId = dto.SavingsPlanId.HasValue && savingsMap.TryGetValue(dto.SavingsPlanId.Value, out var ms) ? ms : null;
                // SecurityTransactionId has no FK; remap it when the referenced posting was
                // imported, keep the original value otherwise (read-only reference).
                Guid? securityTransactionId = dto.SecurityTransactionId.HasValue && postingMap.TryGetValue(dto.SecurityTransactionId.Value, out var mp) ? mp : dto.SecurityTransactionId;
                var entity = new StatementEntry(mappedImportId, dto.BookingDate, dto.Amount, dto.Subject, dto.RawHash, dto.RecipientName, dto.ValutaDate, dto.CurrencyCode, dto.BookingDescription, dto.IsAnnounced, dto.IsCostNeutral);
                entity.AssignBackupDto(dto with { StatementImportId = mappedImportId, ContactId = contactId, SavingsPlanId = savingsPlanId, SecurityTransactionId = securityTransactionId });
                _db.StatementEntries.Add(entity);
                statementEntryIdMap[dto.Id] = entity.Id;
                if (progress.SubStep % 100 == 0)
                {
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // StatementDrafts + Entries
        ProgressChanged?.Invoke(this, progress.SetDescription("Statement Drafts"));
        if (root.TryGetProperty("StatementDrafts", out var drafts) && drafts.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementDraft.StatementDraftBackupDto>>(drafts.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementDraft.StatementDraftBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: StatementDraft create - BackupId={BackupId}, OriginalFile={OriginalFile}", dto.Id, dto.OriginalFileName);
                var originalFileName = string.IsNullOrWhiteSpace(dto.OriginalFileName) ? "backup" : dto.OriginalFileName;
                var entity = new StatementDraft(userId, originalFileName, dto.AccountName, dto.Description, dto.Status);
                if (dto.DetectedAccountId.HasValue && accountMap.TryGetValue(dto.DetectedAccountId.Value, out var mapped)) entity.SetDetectedAccount(mapped);
                // Note: legacy embedded file bytes handled in older format; skip unless explicitly present in JSON root as "OriginalFileContent" entries
                _db.StatementDrafts.Add(entity);
                await _db.SaveChangesAsync(ct);
                draftMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        ProgressChanged?.Invoke(this, progress.SetDescription("Statement Draft Entries"));
        Dictionary<Guid, StatementDraftEntry> statementDraftEntryCollection = new Dictionary<Guid, StatementDraftEntry>();
        if (root.TryGetProperty("StatementDraftEntries", out var draftEntries) && draftEntries.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementDraftEntry.StatementDraftEntryBackupDto>>(draftEntries.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementDraftEntry.StatementDraftEntryBackupDto>();
            foreach (var dto in list)
            {
                backupDraftEntryIds.Add(dto.Id);
            }
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            var entryNo = 0;
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: StatementDraftEntry create - BackupId={BackupId}, BookingDate={BookingDate}, Amount={Amount}", dto.Id, dto.BookingDate, dto.Amount);
                if (!draftMap.TryGetValue(dto.DraftId, out var draftId)) { ProgressChanged?.Invoke(this, progress.IncSub()); continue; }
                var draft = await _db.StatementDrafts.FirstAsync(x => x.Id == draftId, ct);

                var entry = new StatementDraftEntry(
                    ++entryNo,
                    draft.Id,
                    dto.BookingDate,
                    dto.Amount,
                    dto.Subject,
                    dto.RecipientName,
                    dto.ValutaDate,
                    dto.CurrencyCode,
                    dto.BookingDescription,
                    dto.IsAnnounced,
                    dto.IsCostNeutral,
                    dto.Status);
                if (dto.ContactId.HasValue && contactMap.TryGetValue(dto.ContactId.Value, out var mappedC)) entry.AssignContactWithoutAccounting(mappedC, manual: dto.IsContactManual);
                if (dto.SavingsPlanId.HasValue && savingsMap.TryGetValue(dto.SavingsPlanId.Value, out var mappedS)) entry.AssignSavingsPlan(mappedS);
                if (dto.ArchiveSavingsPlanOnBooking) entry.SetArchiveSavingsPlanOnBooking(true);
                if (dto.SplitDraftId.HasValue && draftMap.TryGetValue(dto.SplitDraftId.Value, out var mappedSplit)) entry.AssignSplitDraft(mappedSplit);
                if (dto.SecurityId.HasValue)
                {
                    Guid? mapped = null; if (securityMap.TryGetValue(dto.SecurityId.Value, out var m)) mapped = m;
                    entry.SetSecurity(mapped, dto.SecurityTransactionType, dto.SecurityQuantity, dto.SecurityFeeAmount, dto.SecurityTaxAmount);
                }
                _db.StatementDraftEntries.Add(entry);
                statementDraftEntryCollection.Add(dto.Id, entry);
                if (progress.SubStep % 100 == 0)
                {
                    await _db.SaveChangesAsync(ct);
                    foreach (var kvp in statementDraftEntryCollection)
                        draftEntryMap[kvp.Key] = kvp.Value.Id;
                    statementDraftEntryCollection.Clear();
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
            foreach (var kvp in statementDraftEntryCollection)
                draftEntryMap[kvp.Key] = kvp.Value.Id;
            statementDraftEntryCollection.Clear();
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        ProgressChanged?.Invoke(this, progress.SetDescription("Report Favorites"));
        if (root.TryGetProperty("ReportFavorites", out var favsEl) && favsEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Reports.ReportFavorite.ReportFavoriteBackupDto>>(favsEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Reports.ReportFavorite.ReportFavoriteBackupDto>();
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: ReportFavorite create - BackupId={BackupId}, Name={Name}", dto.Id, dto.Name);
                var entity = new ReportFavorite(userId, dto.Name, dto.PostingKind, dto.IncludeCategory, dto.Interval, dto.ComparePrevious, dto.CompareYear, dto.ShowChart, dto.Expandable, dto.Take);
                // remap entity references in the filter lists to the newly created ids
                var adjusted = dto with
                {
                    AccountIdsCsv = RemapCsvIds(dto.AccountIdsCsv, accountMap),
                    ContactIdsCsv = RemapCsvIds(dto.ContactIdsCsv, contactMap),
                    SavingsPlanIdsCsv = RemapCsvIds(dto.SavingsPlanIdsCsv, savingsMap),
                    SecurityIdsCsv = RemapCsvIds(dto.SecurityIdsCsv, securityMap),
                    ContactCategoryIdsCsv = RemapCsvIds(dto.ContactCategoryIdsCsv, contactCatMap),
                    SavingsPlanCategoryIdsCsv = RemapCsvIds(dto.SavingsPlanCategoryIdsCsv, savingsCatMap),
                    SecurityCategoryIdsCsv = RemapCsvIds(dto.SecurityCategoryIdsCsv, securityCatMap)
                };
                entity.AssignBackupDto(adjusted);
                _db.ReportFavorites.Add(entity);
                reportMap[dto.Id] = entity.Id;
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        ProgressChanged?.Invoke(this, progress.SetDescription("Home KPI"));
        if (root.TryGetProperty("HomeKpis", out var kpisEl) && kpisEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Reports.HomeKpi.HomeKpiBackupDto>>(kpisEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Reports.HomeKpi.HomeKpiBackupDto>();
            foreach (var dto in list)
            {
                Guid? favId = null;
                if (dto.ReportFavoriteId.HasValue && reportMap.TryGetValue(dto.ReportFavoriteId.Value, out var rf)) favId = rf;
                var entity = new HomeKpi(userId, dto.Kind, dto.DisplayMode, dto.SortOrder, favId);
                if (!string.IsNullOrWhiteSpace(dto.Title)) entity.SetTitle(dto.Title);
                if (dto.PredefinedType.HasValue) entity.SetPredefined(dto.PredefinedType.Value);
                if (dto.Id != Guid.Empty) _db.Entry(entity).Property("Id").CurrentValue = dto.Id;
                if (dto.CreatedUtc != default) _db.Entry(entity).Property("CreatedUtc").CurrentValue = DateTime.SpecifyKind(dto.CreatedUtc, DateTimeKind.Utc);
                if (dto.ModifiedUtc.HasValue) _db.Entry(entity).Property("ModifiedUtc").CurrentValue = DateTime.SpecifyKind(dto.ModifiedUtc.Value, DateTimeKind.Utc);
                _db.HomeKpis.Add(entity);
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // ReportSuppressedExpectations (optional section - backups predating the feature omit it)
        if (root.TryGetProperty("ReportSuppressedExpectations", out var suppressedEl) && suppressedEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Reports.ReportSuppressedExpectation.ReportSuppressedExpectationBackupDto>>(suppressedEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Reports.ReportSuppressedExpectation.ReportSuppressedExpectationBackupDto>();
            foreach (var dto in list)
            {
                // Scoped to a favorite: skip entries whose favorite was not part of the backup.
                if (!reportMap.TryGetValue(dto.ReportFavoriteId, out var newFavoriteId))
                {
                    continue;
                }
                // The entity id points at the remapped account/contact/savings plan/security.
                var entityMap = dto.Kind switch
                {
                    PostingKind.Bank => accountMap,
                    PostingKind.Contact => contactMap,
                    PostingKind.SavingsPlan => savingsMap,
                    PostingKind.Security => securityMap,
                    _ => null
                };
                if (entityMap is null || !entityMap.TryGetValue(dto.EntityId, out var newEntityId))
                {
                    continue;
                }
                if (dto.PostingId.HasValue && !postingMap.ContainsKey(dto.PostingId.Value))
                {
                    continue;
                }
                var entity = new ReportSuppressedExpectation(userId, newFavoriteId, dto.Kind, newEntityId, dto.PriorYearDate);
                var newPostingId = dto.PostingId.HasValue ? postingMap[dto.PostingId.Value] : (Guid?)null;
                entity.AssignBackupDto(dto with { OwnerUserId = userId, ReportFavoriteId = newFavoriteId, EntityId = newEntityId, PostingId = newPostingId });
                _db.ReportSuppressedExpectations.Add(entity);
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Notifications
        ProgressChanged?.Invoke(this, progress.SetDescription("Notifications"));
        if (root.TryGetProperty("Notifications", out var notificationsEl) && notificationsEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Notifications.Notification.NotificationBackupDto>>(notificationsEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Notifications.Notification.NotificationBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: Notification create - BackupId={BackupId}, OwnerUserId={OwnerUserId}, Title={Title}", dto.Id, dto.OwnerUserId, dto.Title);
                if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Message))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                // Backup ids are reused via AssignBackupDto; skip already existing notifications
                // so a merge import stays idempotent instead of failing on the primary key.
                if (await _db.Notifications.AnyAsync(n => n.Id == dto.Id, ct))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var adjusted = dto;
                if (!string.IsNullOrWhiteSpace(dto.TriggerEventKey)
                    && dto.TriggerEventKey.StartsWith("account-integrity:", StringComparison.Ordinal))
                {
                    var parts = dto.TriggerEventKey.Split(':');
                    if (parts.Length >= 3
                        && Guid.TryParse(parts[1], out var oldAccountId)
                        && accountMap.TryGetValue(oldAccountId, out var mappedAccountId))
                    {
                        parts[1] = mappedAccountId.ToString();
                        adjusted = adjusted with { TriggerEventKey = string.Join(':', parts) };
                    }
                    else
                    {
                        // Without an account mapping the key would point nowhere and create a
                        // dead notification action. Remove it instead of retaining a stale id.
                        adjusted = adjusted with { TriggerEventKey = null };
                    }
                }
                var entity = new FinanceManager.Domain.Notifications.Notification();
                entity.AssignBackupDto(adjusted);
                // AssignBackupDto intentionally does not carry OwnerUserId - bind the notification
                // to the importing user so it does not become global.
                entity.OwnerUserId = userId;
                _db.Notifications.Add(entity);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // PortfolioKpiConfigurations (optional section - backups predating the feature omit it).
        // Upsert semantics: exactly one configuration row exists per user (unique OwnerUserId) and
        // ClearUserDataAsync deliberately leaves it untouched, so an existing row is updated in
        // place while old backups without this section keep the current configuration.
        ProgressChanged?.Invoke(this, progress.SetDescription("Portfolio KPI Configuration"));
        if (root.TryGetProperty("PortfolioKpiConfigurations", out var portfolioKpiEl) && portfolioKpiEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Portfolio.PortfolioKpiConfiguration.PortfolioKpiConfigurationBackupDto>>(portfolioKpiEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Portfolio.PortfolioKpiConfiguration.PortfolioKpiConfigurationBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: PortfolioKpiConfiguration create - BackupId={BackupId}, OwnerUserId={OwnerUserId}", dto.Id, dto.OwnerUserId);
                if (string.IsNullOrWhiteSpace(dto.ActiveTileIds) || string.IsNullOrWhiteSpace(dto.TileOrder))
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }
                var existing = await _db.PortfolioKpiConfigurations.FirstOrDefaultAsync(c => c.OwnerUserId == userId, ct);
                if (existing is null)
                {
                    var entity = new FinanceManager.Domain.Portfolio.PortfolioKpiConfiguration(userId, dto.ActiveTileIds, dto.TileOrder);
                    entity.AssignBackupDto(dto);
                    _db.PortfolioKpiConfigurations.Add(entity);
                }
                else
                {
                    existing.AssignBackupDto(dto);
                }
                await _db.SaveChangesAsync(ct);
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // AttachmentCategories (create) - must be created before attachments to satisfy FK constraints
        ProgressChanged?.Invoke(this, progress.SetDescription("Attachment Categories"));
        if (root.TryGetProperty("AttachmentCategories", out var attCatsEl) && attCatsEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Attachments.AttachmentCategory.AttachmentCategoryBackupDto>>(attCatsEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Attachments.AttachmentCategory.AttachmentCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                if (string.IsNullOrWhiteSpace(dto.Name)) { progress.IncSub(); continue; }
                var entity = new FinanceManager.Domain.Attachments.AttachmentCategory(userId, dto.Name);
                // apply backup metadata early so Id/CreatedUtc/ModifiedUtc/SymbolAttachmentId are preserved
                entity.AssignBackupDto(dto);
                _db.AttachmentCategories.Add(entity);
                await _db.SaveChangesAsync(ct);
                attachmentCatMap[dto.Id] = entity.Id;
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Attachments
        ProgressChanged?.Invoke(this, progress.SetDescription("Attachments"));
        var attachmentMap = new Dictionary<Guid, Guid>();
        Queue<AttachmentBackupDto> references = new Queue<AttachmentBackupDto>();
        if (root.TryGetProperty("Attachments", out var attsEl) && attsEl.ValueKind == JsonValueKind.Array)
        {
            var attDtos = JsonSerializer.Deserialize<List<FinanceManager.Domain.Attachments.Attachment.AttachmentBackupDto>>(attsEl.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Attachments.Attachment.AttachmentBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(attDtos.Count));
            var processAttachmentDto = new Action<AttachmentBackupDto>((dto) =>
            {
                try
                {
                    Guid targetEntityId = dto.EntityId;
                    switch (dto.EntityKind)
                    {
                        case AttachmentEntityKind.ContactCategory:
                            if (contactCatMap.TryGetValue(dto.EntityId, out var mcc)) targetEntityId = mcc;
                            break;
                        case AttachmentEntityKind.Contact:
                            if (contactMap.TryGetValue(dto.EntityId, out var mc)) targetEntityId = mc;
                            break;
                        case AttachmentEntityKind.SecurityCategory:
                            if (securityCatMap.TryGetValue(dto.EntityId, out var msc)) targetEntityId = msc;
                            break;
                        case AttachmentEntityKind.Security:
                            if (securityMap.TryGetValue(dto.EntityId, out var ms)) targetEntityId = ms;
                            break;
                        case AttachmentEntityKind.SavingsPlanCategory:
                            if (savingsCatMap.TryGetValue(dto.EntityId, out var mspc)) targetEntityId = mspc;
                            break;
                        case AttachmentEntityKind.SavingsPlan:
                            if (savingsMap.TryGetValue(dto.EntityId, out var msp)) targetEntityId = msp;
                            break;
                        case AttachmentEntityKind.Account:
                            if (accountMap.TryGetValue(dto.EntityId, out var ma)) targetEntityId = ma;
                            break;
                        case AttachmentEntityKind.StatementDraft:
                            if (draftMap.TryGetValue(dto.EntityId, out var md)) targetEntityId = md;
                            break;
                        default:
                            break;
                    }

                    // map category id to newly created attachment category if present to avoid FK violations
                    Guid? mappedCategory = null;
                    if (dto.CategoryId.HasValue && attachmentCatMap.TryGetValue(dto.CategoryId.Value, out var mcat)) mappedCategory = mcat;
                    else mappedCategory = dto.CategoryId;

                    var att = new FinanceManager.Domain.Attachments.Attachment(userId, dto.EntityKind, targetEntityId, dto.FileName, dto.ContentType, dto.SizeBytes, dto.Sha256, mappedCategory, dto.Content, dto.Url, dto.ReferenceAttachmentId, dto.Role);
                    _db.Attachments.Add(att);
                    _db.SaveChanges();
                    attachmentMap[dto.Id] = att.Id;
                }
                catch (Exception ex)
                {
                    // ignore individual attachment failures
                    _logger.LogWarning("Failed to import attachment {AttachmentId}: {Message}", dto.Id, ex.Message);
                }
            });
            foreach (var dto in attDtos)
            {
                if (dto.ReferenceAttachmentId is not null)
                    references.Enqueue(dto);
                else
                {
                    processAttachmentDto(dto);
                    ProgressChanged?.Invoke(this, progress.IncSub());
                }
            }
            while (references.TryDequeue(out var dto))
            {
                if (!attachmentMap.TryGetValue(dto.ReferenceAttachmentId!.Value, out var refId))
                    continue;
                var exists = await _db.Attachments.AnyAsync(a => a.Id == refId, ct);
                if (exists)
                {
                    dto = dto with { ReferenceAttachmentId = refId };
                    processAttachmentDto(dto);
                }
                else
                    _logger.LogWarning("Failed to import attachment {AttachmentId}: referenced attachment {ReferenceAttachmentId} does not exist", dto.Id, dto.ReferenceAttachmentId);
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Remap symbol attachment ids in DTOs and apply AssignBackupDto on created entities
        ProgressChanged?.Invoke(this, progress.SetDescription("Apply backup DTOs"));

        // ContactCategories
        if (root.TryGetProperty("ContactCategories", out var contactCategoriesApply) && contactCategoriesApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.ContactCategory.ContactCategoryBackupDto>>(contactCategoriesApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.ContactCategory.ContactCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                _logger.LogDebug("ImportVersion3: ContactCategories create - BackupId={BackupId}, Name={Name}, SymbolAttachmentId={SymbolAttachmentId}", dto.Id, dto.Name, dto.SymbolAttachmentId);
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue)
                    if (attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt))
                        adjusted = dto with { SymbolAttachmentId = newAtt };
                    else
                        adjusted = dto with { SymbolAttachmentId = null };
                if (contactCatMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.ContactCategories.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // AliasNames (apply)
        if (root.TryGetProperty("AliasNames", out var aliasNamesApply) && aliasNamesApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.AliasName.AliasNameBackupDto>>(aliasNamesApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.AliasName.AliasNameBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (contactMap.TryGetValue(dto.ContactId, out var mappedContact)) adjusted = adjusted with { ContactId = mappedContact };
                if (aliasMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.AliasNames.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // SecurityCategories
        if (root.TryGetProperty("SecurityCategories", out var secCatsApply) && secCatsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.SecurityCategory.SecurityCategoryBackupDto>>(secCatsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.SecurityCategory.SecurityCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = dto with { SymbolAttachmentId = newAtt };
                if (securityCatMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.SecurityCategories.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // SavingsPlanCategories
        if (root.TryGetProperty("SavingsPlanCategories", out var spCatsApply) && spCatsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Savings.SavingsPlanCategory.SavingsPlanCategoryBackupDto>>(spCatsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Savings.SavingsPlanCategory.SavingsPlanCategoryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = dto with { SymbolAttachmentId = newAtt };
                if (savingsCatMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.SavingsPlanCategories.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // Securities
        if (root.TryGetProperty("Securities", out var secsApply) && secsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.Security.SecurityBackupDto>>(secsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.Security.SecurityBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = adjusted with { SymbolAttachmentId = newAtt };
                if (dto.CategoryId.HasValue && securityCatMap.TryGetValue(dto.CategoryId.Value, out var mappedCat)) adjusted = adjusted with { CategoryId = mappedCat };

                if (securityMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.Securities.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // SecurityPrices (apply) - remap SecurityId and apply backup DTOs to created entities
        if (root.TryGetProperty("SecurityPrices", out var secPricesApply) && secPricesApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Securities.SecurityPrice.SecurityPriceBackupDto>>(secPricesApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Securities.SecurityPrice.SecurityPriceBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                try
                {
                    var adjusted = dto;
                    if (dto.SecurityId != Guid.Empty && securityMap.TryGetValue(dto.SecurityId, out var mappedSec)) adjusted = adjusted with { SecurityId = mappedSec };

                    if (securityPricesMap.TryGetValue(dto.Id, out var mappedPriceId))
                    {
                        var priceEntity = await _db.SecurityPrices.FirstAsync(x => x.Id == mappedPriceId, ct);
                        priceEntity.AssignBackupDto(adjusted);
                        if (progress.SubStep % 100 == 0)
                            await _db.SaveChangesAsync(ct);
                    }
                }
                catch
                {
                    // ignore individual failures to keep apply resilient
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // SavingsPlans
        if (root.TryGetProperty("SavingsPlans", out var spsApply) && spsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Savings.SavingsPlan.SavingsPlanBackupDto>>(spsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Savings.SavingsPlan.SavingsPlanBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = dto with { SymbolAttachmentId = newAtt };
                if (dto.CategoryId.HasValue && savingsCatMap.TryGetValue(dto.CategoryId.Value, out var mappedCat)) adjusted = adjusted with { CategoryId = mappedCat };

                if (savingsMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.SavingsPlans.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Accounts
        if (root.TryGetProperty("Accounts", out var accApply) && accApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Accounts.Account.AccountBackupDto>>(accApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Accounts.Account.AccountBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = adjusted with { SymbolAttachmentId = newAtt };
                if (!dto.BankContactId.Equals(Guid.Empty) && contactMap.TryGetValue(dto.BankContactId, out var mbc)) adjusted = adjusted with { BankContactId = mbc };
                else
                {
                    var bank = _db.Contacts.FirstOrDefault(c => c.Type == ContactType.Bank && c.Name == dto.Name);
                    if (bank is null)
                    {
                        _logger.LogWarning("Failed to import account {AccountId}: no matching bank contact found for name {Name}", dto.Id, dto.Name);
                        ProgressChanged?.Invoke(this, progress.IncSub());
                        continue;
                    }
                    adjusted = adjusted with { BankContactId = bank.Id };
                }
                if (accountMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.Accounts.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // Contacts
        if (root.TryGetProperty("Contacts", out var contactsApply) && contactsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Contacts.Contact.ContactBackupDto>>(contactsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Contacts.Contact.ContactBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                // remap symbol attachment id
                if (dto.SymbolAttachmentId.HasValue && attachmentMap.TryGetValue(dto.SymbolAttachmentId.Value, out var newAtt)) adjusted = adjusted with { SymbolAttachmentId = newAtt };
                // remap category id to newly created contact category id (avoid FK violation)
                if (dto.CategoryId.HasValue && contactCatMap.TryGetValue(dto.CategoryId.Value, out var mappedCat)) adjusted = adjusted with { CategoryId = mappedCat };
                if (contactMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.Contacts.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Postings (apply)
        if (root.TryGetProperty("Postings", out var postApply) && postApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Postings.Posting.PostingBackupDto>>(postApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Postings.Posting.PostingBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                Guid? accountId = dto.AccountId.HasValue && accountMap.TryGetValue(dto.AccountId.Value, out var a) ? a : null;
                Guid? contactId = dto.ContactId.HasValue && contactMap.TryGetValue(dto.ContactId.Value, out var c) ? c : null;
                Guid? savingsPlanId = dto.SavingsPlanId.HasValue && savingsMap.TryGetValue(dto.SavingsPlanId.Value, out var s) ? s : null;
                Guid? securityId = dto.SecurityId.HasValue && securityMap.TryGetValue(dto.SecurityId.Value, out var sd) ? sd : null;
                Guid? groupId = dto.GroupId;
                if (dto.GroupId.HasValue && dto.GroupId != Guid.Empty)
                {
                    groupId = postingGroupIdMap.TryGetValue(dto.GroupId.Value, out var mappedGroup) ? mappedGroup : null;
                }
                Guid? reversedByPostingId = dto.ReversedByPostingId.HasValue && postingMap.TryGetValue(dto.ReversedByPostingId.Value, out var mappedReversedBy) ? mappedReversedBy : null;
                Guid? reversalForPostingId = dto.ReversalForPostingId.HasValue && postingMap.TryGetValue(dto.ReversalForPostingId.Value, out var mappedReversalFor) ? mappedReversalFor : null;
                Guid? parentId = dto.ParentId.HasValue && postingMap.TryGetValue(dto.ParentId.Value, out var mappedParent) ? mappedParent : null;
                Guid? linkedPostingId = dto.LinkedPostingId.HasValue && postingMap.TryGetValue(dto.LinkedPostingId.Value, out var mappedLinked) ? mappedLinked : null;
                // SourceId references either a statement entry (posting created from the account
                // statement import) or a statement draft entry (posting booked from a statement draft).
                // Remap it to the restored entry id; a backup entry that could not be imported is
                // unresolvable and the reference is reset to a fresh non-referential id (the
                // null-equivalent) rather than keeping the dangling backup id. Source values that never
                // named a backup entry stay untouched — they are opaque lineage markers.
                var sourceId = dto.SourceId;
                var isBackupStatementEntry = backupStatementEntryIds.Contains(dto.SourceId);
                var isBackupDraftEntry = backupDraftEntryIds.Contains(dto.SourceId);
                if (isBackupStatementEntry && isBackupDraftEntry)
                {
                    // Pathological id collision across both backup entity kinds: the source kind cannot
                    // be determined, so fail closed instead of guessing a wrong reference kind.
                    sourceId = Guid.NewGuid();
                }
                else if (draftEntryMap.TryGetValue(dto.SourceId, out var mappedSourceDraftEntryId))
                {
                    sourceId = mappedSourceDraftEntryId;
                }
                else if (statementEntryIdMap.TryGetValue(dto.SourceId, out var mappedSourceEntryId))
                {
                    sourceId = mappedSourceEntryId;
                }
                else if (isBackupStatementEntry || isBackupDraftEntry)
                {
                    sourceId = Guid.NewGuid();
                }
                adjusted = adjusted with
                {
                    SourceId = sourceId,
                    AccountId = accountId,
                    ContactId = contactId,
                    SavingsPlanId = savingsPlanId,
                    SecurityId = securityId,
                    GroupId = groupId,
                    ReversedByPostingId = reversedByPostingId,
                    ReversalForPostingId = reversalForPostingId,
                    ParentId = parentId,
                    LinkedPostingId = linkedPostingId
                };

                if (postingMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.Postings.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted);
                    if (progress.SubStep % 100 == 0)
                        await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        // StatementDrafts (apply) - preserve entries that are stored separately in the backup
        if (root.TryGetProperty("StatementDrafts", out var draftsApply) && draftsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementDraft.StatementDraftBackupDto>>(draftsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementDraft.StatementDraftBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var adjusted = dto;
                if (dto.DetectedAccountId.HasValue && accountMap.TryGetValue(dto.DetectedAccountId.Value, out var mappedAccount)) adjusted = adjusted with { DetectedAccountId = mappedAccount };

                if (draftMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.StatementDrafts.FirstAsync(x => x.Id == mappedId, ct);
                    entity.AssignBackupDto(adjusted, false);
                    await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
        }
        ProgressChanged?.Invoke(this, progress.Inc());


        if (root.TryGetProperty("StatementDraftEntries", out var draftEntriesApply) && draftEntriesApply.ValueKind == JsonValueKind.Array)
        {
            var listEntries = JsonSerializer.Deserialize<List<FinanceManager.Domain.Statements.StatementDraftEntry.StatementDraftEntryBackupDto>>(draftEntriesApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Statements.StatementDraftEntry.StatementDraftEntryBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(listEntries.Count));
            foreach (var dto in listEntries)
            {
                var adjusted = dto;
                if (draftMap.TryGetValue(dto.DraftId, out var mappedDraft)) adjusted = adjusted with { DraftId = mappedDraft };
                if (dto.ContactId.HasValue && contactMap.TryGetValue(dto.ContactId.Value, out var mappedC)) adjusted = adjusted with { ContactId = mappedC };
                if (dto.SavingsPlanId.HasValue && savingsMap.TryGetValue(dto.SavingsPlanId.Value, out var mappedS)) adjusted = adjusted with { SavingsPlanId = mappedS };
                if (dto.SplitDraftId.HasValue && draftMap.TryGetValue(dto.SplitDraftId.Value, out var mappedSplit)) adjusted = adjusted with { SplitDraftId = mappedSplit };
                if (dto.SecurityId.HasValue && securityMap.TryGetValue(dto.SecurityId.Value, out var mappedSec)) adjusted = adjusted with { SecurityId = mappedSec };


                if (draftEntryMap.TryGetValue(dto.Id, out var mappedId))
                {
                    var entity = await _db.StatementDraftEntries.FirstAsync(x => x.Id == mappedId);
                    entity.AssignBackupDto(adjusted);
                    if (progress.SubStep % 100 == 0)
                        await _db.SaveChangesAsync(ct);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Attachments(apply): remap EntityId and ReferenceAttachmentId and apply DTOs to persisted Attachment entities
        if (root.TryGetProperty("Attachments", out var attsApply) && attsApply.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<FinanceManager.Domain.Attachments.Attachment.AttachmentBackupDto>>(attsApply.GetRawText(), jsonOptions) ?? new List<FinanceManager.Domain.Attachments.Attachment.AttachmentBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                try
                {
                    var adjusted = dto;
                    // remap entity id targets using maps built earlier
                    switch (dto.EntityKind)
                    {
                        case AttachmentEntityKind.ContactCategory:
                            if (contactCatMap.TryGetValue(dto.EntityId, out var mcc)) adjusted = adjusted with { EntityId = mcc };
                            break;
                        case AttachmentEntityKind.Contact:
                            if (contactMap.TryGetValue(dto.EntityId, out var mc)) adjusted = adjusted with { EntityId = mc };
                            break;
                        case AttachmentEntityKind.SecurityCategory:
                            if (securityCatMap.TryGetValue(dto.EntityId, out var msc)) adjusted = adjusted with { EntityId = msc };
                            break;
                        case AttachmentEntityKind.Security:
                            if (securityMap.TryGetValue(dto.EntityId, out var ms)) adjusted = adjusted with { EntityId = ms };
                            break;
                        case AttachmentEntityKind.SavingsPlanCategory:
                            if (savingsCatMap.TryGetValue(dto.EntityId, out var mspc)) adjusted = adjusted with { EntityId = mspc };
                            break;
                        case AttachmentEntityKind.SavingsPlan:
                            if (savingsMap.TryGetValue(dto.EntityId, out var msp)) adjusted = adjusted with { EntityId = msp };
                            break;
                        case AttachmentEntityKind.Account:
                            if (accountMap.TryGetValue(dto.EntityId, out var ma)) adjusted = adjusted with { EntityId = ma };
                            break;
                        case AttachmentEntityKind.StatementDraft:
                            if (draftMap.TryGetValue(dto.EntityId, out var md)) adjusted = adjusted with { EntityId = md };
                            break;
                        default:
                            break;
                    }

                    // remap reference attachment id
                    if (dto.ReferenceAttachmentId.HasValue && attachmentMap.TryGetValue(dto.ReferenceAttachmentId.Value, out var newRef))
                        adjusted = adjusted with { ReferenceAttachmentId = newRef };

                    // remap category id on apply
                    if (dto.CategoryId.HasValue && attachmentCatMap.TryGetValue(dto.CategoryId.Value, out var mappedCat)) adjusted = adjusted with { CategoryId = mappedCat };

                    // locate created attachment entity and apply DTO
                    if (attachmentMap.TryGetValue(dto.Id, out var mappedId))
                    {
                        var entity = await _db.Attachments.FirstAsync(x => x.Id == mappedId, ct);
                        entity.AssignBackupDto(adjusted);
                        if (progress.SubStep % 100 == 0)
                            await _db.SaveChangesAsync(ct);
                    }
                }
                catch
                {
                    // ignore individual attachment apply failures to keep overall import resilient
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }

        ProgressChanged?.Invoke(this, progress.Inc());

        // MCP payload sections (accesses, scopes, audit entries/changes, ai action requests)
        // are intentionally NOT imported: they describe operational/installation state —
        // credentials, the approval queue and the revision-safe audit chain — not finance
        // data. ClearUserDataAsync leaves those tables untouched, so existing PATs, the
        // running approval queue and the audit chain survive a restore intact.

        // CurrencyExchangeRates (optional section; global cross-user reference pool —
        // intentionally no OwnerUserId and NOT cleared by ClearUserDataAsync): reseed the
        // cache from the backup. Existing (CurrencyCode, Date, Source) rows are kept —
        // dedupe instead of duplicating shared reference data. Missing section = empty.
        ProgressChanged?.Invoke(this, progress.SetDescription("Currency Exchange Rates"));
        if (root.TryGetProperty("CurrencyExchangeRates", out var fxRatesEl) && fxRatesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<CurrencyExchangeRate.CurrencyExchangeRateBackupDto>>(fxRatesEl.GetRawText(), jsonOptions) ?? new List<CurrencyExchangeRate.CurrencyExchangeRateBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            foreach (var dto in list)
            {
                var normalized = (dto.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
                var existing = await _db.CurrencyExchangeRates
                    .FirstOrDefaultAsync(r => r.CurrencyCode == normalized && r.Date == dto.Date.Date && r.Source == dto.Source, ct);
                if (existing is null)
                {
                    var entity = new CurrencyExchangeRate(normalized, dto.Date, dto.RatePerEur, dto.Source);
                    entity.AssignBackupDto(dto with { CurrencyCode = normalized });
                    _db.CurrencyExchangeRates.Add(entity);
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // ManualCurrencyExchangeRates (optional section; user-owned fallback data separate from the
        // global reference pool). Missing section = empty, so backups predating the feature remain readable.
        ProgressChanged?.Invoke(this, progress.SetDescription("Manual Currency Exchange Rates"));
        if (root.TryGetProperty("ManualCurrencyExchangeRates", out var manualFxRatesEl) && manualFxRatesEl.ValueKind == JsonValueKind.Array)
        {
            var list = JsonSerializer.Deserialize<List<ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto>>(manualFxRatesEl.GetRawText(), jsonOptions) ?? new List<ManualCurrencyExchangeRate.ManualCurrencyExchangeRateBackupDto>();
            ProgressChanged?.Invoke(this, progress.InitSub(list.Count));
            var pendingByKey = new Dictionary<(string CurrencyCode, DateTime Date), ManualCurrencyExchangeRate>();
            foreach (var dto in list)
            {
                var normalized = (dto.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
                var date = dto.Date.Date;
                var isValidCurrency = normalized.Length == 3 && normalized.All(c => c is >= 'A' and <= 'Z') && normalized != "EUR";
                if (!isValidCurrency || dto.RatePerEur <= 0m || date > DateTime.Today)
                {
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }

                var key = (normalized, date);
                if (pendingByKey.TryGetValue(key, out var pending))
                {
                    // Duplicate rows inside one backup cannot create duplicate database keys; the last row wins,
                    // matching repeated correction through the public upsert endpoint.
                    pending.UpdateRate(dto.RatePerEur);
                    ProgressChanged?.Invoke(this, progress.IncSub());
                    continue;
                }

                var adjusted = dto with { OwnerUserId = userId, CurrencyCode = normalized, Date = date };
                var existing = await _db.ManualCurrencyExchangeRates
                    .FirstOrDefaultAsync(r => r.OwnerUserId == userId && r.CurrencyCode == normalized && r.Date == date, ct);
                if (existing is null)
                {
                    var entity = new ManualCurrencyExchangeRate(userId, normalized, date, dto.RatePerEur);
                    entity.AssignBackupDto(adjusted);
                    _db.ManualCurrencyExchangeRates.Add(entity);
                    pendingByKey[key] = entity;
                }
                else
                {
                    // Merge imports can encounter the same owner/currency/date key with a different
                    // database id. Correct the rate in place instead of mutating the primary key.
                    existing.UpdateRate(dto.RatePerEur);
                    pendingByKey[key] = existing;
                }
                ProgressChanged?.Invoke(this, progress.IncSub());
            }
            await _db.SaveChangesAsync(ct);
        }
        ProgressChanged?.Invoke(this, progress.Inc());

        // Account reconciliation protocol: last regular data step, applied atomically. Until this
        // point the pre-existing protocol and its immutable evidence remain untouched; an old backup
        // without the optional sections leaves it unchanged as well.
        ProgressChanged?.Invoke(this, progress.SetDescription("Account Reconciliation Protocol"));
        await ImportReconciliationProtocolAsync(root, userId, replaceExisting, accountMap, currentRestoreStartedUtc, jsonOptions, ct).ConfigureAwait(false);
        ProgressChanged?.Invoke(this, progress.Inc());

        // Capture accounts introduced by the restore before the final rebuild may overwrite their
        // balances or aggregates. The service is a no-op for users without an open run and clears
        // RestoreStartedUtc only after the capture was durably stored — and only when it is complete.
        // An incomplete capture here means sustained concurrent writes outlasted every bounded retry;
        // the restore must then abort before the rebuild, because the rebuild would overwrite balances
        // and aggregates of the unevidenced accounts. The abort is an interruption like any other:
        // the restore marker stays set, the open run is re-enqueued after the restore and at every
        // application start, and the reconciliation continuation captures the missing accounts with
        // the correct interrupted-restore provenance, corrects them and finishes the state. Without
        // the abort the rebuild itself would stop at the same invariant — one capture pass later and
        // with the evidence already at risk.
        var restoredCapture = await _reconciliationBaselineService.CaptureRestoredAsync(userId, ct).ConfigureAwait(false);
        if (restoredCapture.AccountsMissingCapture.Count > 0)
        {
            throw new AccountBaselineCaptureIncompleteException(userId, restoredCapture.AccountsMissingCapture.Count, AccountBaselineCaptureAbortStage.AfterDataImport);
        }

        ProgressChanged?.Invoke(this, progress.SetDescription("Build Aggregate Postings"));
        ProgressChanged?.Invoke(this, progress.InitSub(postingCount));
        try
        {
            await _aggregateService.RebuildForUserAsync(userId, (step, count) =>
            {
                progress.SubStep = step;
                progress.SubTotal = count;
                ProgressChanged?.Invoke(this, progress);
            }, ct);
        }
        catch (AccountBaselineCaptureIncompleteException captureEx)
        {
            // The rebuild evaluates its own capture invariant context-free as BeforeDataChanges, because
            // a standalone rebuild has not mutated anything yet. Embedded as the final step of this restore
            // the same abort is not state-truthful with that stage: the backup data is already applied and
            // only the derived data rebuild is outstanding. The import is the only place that knows this
            // operation context, so the stage is corrected here to AfterDataImport; the machine-readable
            // error code and the localized user message derive from it. The caught exception is
            // preserved as the inner exception so the actual inner throw site of the rebuild stays
            // visible in the logged diagnostics.
            throw new AccountBaselineCaptureIncompleteException(captureEx.UserId, captureEx.MissingAccountCount, AccountBaselineCaptureAbortStage.AfterDataImport, captureEx);
        }
        ProgressChanged?.Invoke(this, progress.Inc());
    }

    /// <summary>
    /// Imports the optional account reconciliation protocol sections as one atomic data step.
    /// A replacing restore exchanges the existing protocol only when the backup carries any of the
    /// protocol sections; backups predating the feature omit them and therefore preserve the current
    /// evidence. A merging import adopts the protocol only when the user has no run yet, so a
    /// completed run is never reopened and an existing open evidence chain is never mixed with a
    /// second one. The installation-wide bootstrap marker is exported but deliberately ignored here:
    /// it controls the one-time bootstrap of the whole installation and a user backup must not affect
    /// other users (the same operational-state precedent as the MCP sections).
    /// </summary>
    /// <param name="root">Root element of the backup data object.</param>
    /// <param name="userId">Importing owner user identifier.</param>
    /// <param name="replaceExisting">Whether the import replaces the user's data.</param>
    /// <param name="accountMap">Backup account id to imported account id map.</param>
    /// <param name="restoreStartedUtc">Timestamp of the currently running restore.</param>
    /// <param name="jsonOptions">Deserializer options.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task ImportReconciliationProtocolAsync(
        JsonElement root,
        Guid userId,
        bool replaceExisting,
        IReadOnlyDictionary<Guid, Guid> accountMap,
        DateTime restoreStartedUtc,
        JsonSerializerOptions jsonOptions,
        CancellationToken ct)
    {
        var hasRunSection = root.TryGetProperty("AccountReconciliationRuns", out var runsEl) && runsEl.ValueKind == JsonValueKind.Array;
        var hasEntrySection = root.TryGetProperty("AccountReconciliationEntries", out var entriesEl) && entriesEl.ValueKind == JsonValueKind.Array;
        var hasDetailSection = root.TryGetProperty("AccountReconciliationAggregateEntries", out var detailsEl) && detailsEl.ValueKind == JsonValueKind.Array;
        if (!hasRunSection && !hasEntrySection && !hasDetailSection)
        {
            return;
        }

        var runDtos = hasRunSection
            ? JsonSerializer.Deserialize<List<AccountReconciliationRun.AccountReconciliationRunBackupDto>>(runsEl.GetRawText(), jsonOptions) ?? new List<AccountReconciliationRun.AccountReconciliationRunBackupDto>()
            : new List<AccountReconciliationRun.AccountReconciliationRunBackupDto>();
        var entryDtos = hasEntrySection
            ? JsonSerializer.Deserialize<List<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>>(entriesEl.GetRawText(), jsonOptions) ?? new List<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>()
            : new List<AccountReconciliationEntry.AccountReconciliationEntryBackupDto>();
        var detailDtos = hasDetailSection
            ? JsonSerializer.Deserialize<List<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>>(detailsEl.GetRawText(), jsonOptions) ?? new List<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>()
            : new List<AccountReconciliationAggregateEntry.AccountReconciliationAggregateEntryBackupDto>();

        if (!replaceExisting && await _db.AccountReconciliationRuns.AsNoTracking().AnyAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false))
        {
            _logger.LogInformation("Skipping reconciliation protocol import for user {UserId}: merging imports never replace or reopen an existing run", userId);
            return;
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        if (replaceExisting)
        {
            // Delete and save first inside the same transaction. This avoids primary-key insert/delete
            // ordering conflicts when the backup legitimately carries the same protocol ids.
            var existingDetails = await _db.AccountReconciliationAggregateEntries
                .Where(e => e.OwnerUserId == userId)
                .ToListAsync(ct).ConfigureAwait(false);
            var existingEntries = await _db.AccountReconciliationEntries
                .Where(e => e.OwnerUserId == userId)
                .ToListAsync(ct).ConfigureAwait(false);
            var existingRuns = await _db.AccountReconciliationRuns
                .Where(r => r.OwnerUserId == userId)
                .ToListAsync(ct).ConfigureAwait(false);
            _db.AccountReconciliationAggregateEntries.RemoveRange(existingDetails);
            _db.AccountReconciliationEntries.RemoveRange(existingEntries);
            _db.AccountReconciliationRuns.RemoveRange(existingRuns);
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        var existingRunIds = (await _db.AccountReconciliationRuns.AsNoTracking().Select(r => r.Id).ToListAsync(ct).ConfigureAwait(false)).ToHashSet();
        var existingEntryIds = (await _db.AccountReconciliationEntries.AsNoTracking().Select(e => e.Id).ToListAsync(ct).ConfigureAwait(false)).ToHashSet();
        var existingDetailIds = (await _db.AccountReconciliationAggregateEntries.AsNoTracking().Select(e => e.Id).ToListAsync(ct).ConfigureAwait(false)).ToHashSet();

        var runMap = new Dictionary<Guid, Guid>();
        foreach (var dto in runDtos.Take(1))
        {
            var importedStatus = dto.Status is AccountReconciliationStatus.Running or AccountReconciliationStatus.Failed
                ? AccountReconciliationStatus.Pending
                : dto.Status;
            // The serialized RestoreStartedUtc of the backup is deliberately not adopted: it describes
            // an interruption of the exporting installation, not of this import. An open imported run
            // instead receives the timestamp of the restore currently executing here, so a crash during
            // this restore remains distinguishable from an old, already processed interruption.
            var importedRestoreStartedUtc = importedStatus == AccountReconciliationStatus.Completed
                ? (DateTime?)null
                : restoreStartedUtc;
            var entity = new AccountReconciliationRun(userId);
            entity.AssignBackupDto(dto with
            {
                OwnerUserId = userId,
                Status = importedStatus,
                RestoreStartedUtc = importedRestoreStartedUtc
            });
            var importedId = ChooseImportId(dto.Id, existingRunIds);
            SetEntityId(entity, importedId);
            _db.AccountReconciliationRuns.Add(entity);
            runMap[dto.Id] = importedId;
        }
        if (runDtos.Count > 1)
        {
            _logger.LogWarning("Backup contains {RunCount} reconciliation runs for one user; only the first was imported because a run is unique per owner", runDtos.Count);
        }
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        var entryMap = new Dictionary<Guid, Guid>();
        foreach (var dto in entryDtos)
        {
            if (!runMap.TryGetValue(dto.RunId, out var mappedRunId))
            {
                _logger.LogWarning("Skipping reconciliation entry {EntryId}: its run {RunId} is not part of the imported protocol", dto.Id, dto.RunId);
                continue;
            }

            var mappedAccountId = accountMap.TryGetValue(dto.AccountId, out var importedAccountId) ? importedAccountId : dto.AccountId;
            if (mappedAccountId == Guid.Empty)
            {
                _logger.LogWarning("Skipping reconciliation entry {EntryId}: the account id is empty", dto.Id);
                continue;
            }

            var accountName = string.IsNullOrWhiteSpace(dto.AccountName) ? "Unbenanntes Konto" : dto.AccountName;
            var entity = new AccountReconciliationEntry(
                userId,
                mappedRunId,
                mappedAccountId,
                accountName,
                dto.PreviousBalance,
                dto.PreviousBalanceRaw,
                dto.NewBalance,
                dto.BaselineSource,
                dto.WrongAggregateCount,
                dto.MissingAggregateCount,
                dto.SurplusAggregateCount,
                dto.UnreadableAggregateCount,
                dto.LargestAggregateDifference);
            entity.AssignBackupDto(dto with { AccountName = accountName });
            var importedId = ChooseImportId(dto.Id, existingEntryIds);
            SetEntityId(entity, importedId);
            _db.AccountReconciliationEntries.Add(entity);
            entryMap[dto.Id] = importedId;
        }
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        foreach (var dto in detailDtos)
        {
            if (!entryMap.TryGetValue(dto.EntryId, out var mappedEntryId))
            {
                _logger.LogWarning("Skipping reconciliation aggregate detail {DetailId}: its entry {EntryId} is not part of the imported protocol", dto.Id, dto.EntryId);
                continue;
            }
            if (dto.Kind != AggregateDeviationKind.Unreadable
                && (!dto.DateKind.HasValue || !dto.Period.HasValue || !dto.PeriodStart.HasValue || !dto.NewAmount.HasValue))
            {
                _logger.LogWarning("Skipping reconciliation aggregate detail {DetailId}: readable deviations require date kind, period, period start and corrected amount", dto.Id);
                continue;
            }

            var entity = new AccountReconciliationAggregateEntry(
                userId,
                mappedEntryId,
                dto.DateKind,
                dto.Period,
                dto.PeriodStart,
                dto.Kind,
                dto.PreviousAmount,
                dto.RawValue,
                dto.NewAmount);
            entity.AssignBackupDto(dto);
            var importedId = ChooseImportId(dto.Id, existingDetailIds);
            SetEntityId(entity, importedId);
            _db.AccountReconciliationAggregateEntries.Add(entity);
        }
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Chooses the backup id when it is usable and globally free; otherwise assigns a new id.
    /// Dependent rows use the mapping built by the caller, so foreign references follow the new id.
    /// </summary>
    /// <param name="backupId">Im Backup gespeicherte ID des Datensatzes.</param>
    /// <param name="existingIds">Bereits in der Zieldatenbank belegte IDs.</param>
    /// <returns>Die zu verwendende Backup-ID oder eine neu erzeugte kollisionsfreie ID.</returns>
    private static Guid ChooseImportId(Guid backupId, HashSet<Guid> existingIds)
    {
        var id = backupId == Guid.Empty ? Guid.NewGuid() : backupId;
        while (existingIds.Contains(id))
        {
            id = Guid.NewGuid();
        }
        existingIds.Add(id);
        return id;
    }

    /// <summary>
    /// Assigns a restored surrogate id through EF's property infrastructure. Backup restore is the
    /// controlled exception in which persistent identity is preserved when it does not collide with
    /// another owner's row.
    /// </summary>
    /// <typeparam name="TEntity">Konkreter Entitätstyp, dessen persistierte ID gesetzt wird.</typeparam>
    /// <param name="entity">Entität, deren persistierte ID zugewiesen wird.</param>
    /// <param name="id">Zuzuweisende persistierte ID.</param>
    private void SetEntityId<TEntity>(TEntity entity, Guid id) where TEntity : FinanceManager.Domain.Entity
    {
        _db.Entry(entity).Property(nameof(FinanceManager.Domain.Entity.Id)).CurrentValue = id;
    }

    private static string? RemapCsvIds(string? csv, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        if (string.IsNullOrWhiteSpace(csv)) { return null; }
        var mapped = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) && idMap.TryGetValue(g, out var mappedId) ? mappedId : (Guid?)null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .Distinct()
            .ToArray();
        return mapped.Length == 0 ? null : string.Join(',', mapped);
    }

    private static DateTime GetPeriodStart(DateTime date, AggregatePeriod p)
    {
        var d = date.Date;
        return p switch
        {
            AggregatePeriod.Month => new DateTime(d.Year, d.Month, 1),
            AggregatePeriod.Quarter => new DateTime(d.Year, ((d.Month - 1) / 3) * 3 + 1, 1),
            AggregatePeriod.HalfYear => new DateTime(d.Year, (d.Month <= 6 ? 1 : 7), 1),
            AggregatePeriod.Year => new DateTime(d.Year, 1, 1),
            _ => new DateTime(d.Year, d.Month, 1)
        };
    }

    private async Task RebuildAggregatesForUserAsync(Guid userId, CancellationToken ct)
    {
        // Collect owned entity IDs
        var accountIds = await _db.Accounts.AsNoTracking().Where(a => a.OwnerUserId == userId).Select(a => a.Id).ToListAsync(ct);
        var contactIds = await _db.Contacts.AsNoTracking().Where(c => c.OwnerUserId == userId).Select(c => c.Id).ToListAsync(ct);
        var savingsPlanIds = await _db.SavingsPlans.AsNoTracking().Where(s => s.OwnerUserId == userId).Select(s => s.Id).ToListAsync(ct);
        var securityIds = await _db.Securities.AsNoTracking().Where(s => s.OwnerUserId == userId).Select(s => s.Id).ToListAsync(ct);

        // Delete existing aggregates for this user's scope
        var aggsToDelete = _db.PostingAggregates
            .Where(p => (p.AccountId != null && accountIds.Contains(p.AccountId.Value))
                     || (p.ContactId != null && contactIds.Contains(p.ContactId.Value))
                     || (p.SavingsPlanId != null && savingsPlanIds.Contains(p.SavingsPlanId.Value))
                     || (p.SecurityId != null && securityIds.Contains(p.SecurityId.Value)));
        _db.PostingAggregates.RemoveRange(aggsToDelete);
        await _db.SaveChangesAsync(ct);

        // Load postings belonging to this user
        var postings = await _db.Postings.AsNoTracking()
            .Where(p => (p.AccountId != null && accountIds.Contains(p.AccountId.Value))
                     || (p.ContactId != null && contactIds.Contains(p.ContactId.Value))
                     || (p.SavingsPlanId != null && savingsPlanIds.Contains(p.SavingsPlanId.Value))
                     || (p.SecurityId != null && securityIds.Contains(p.SecurityId.Value)))
            .Select(p => new
            {
                p.Kind,
                p.AccountId,
                p.ContactId,
                p.SavingsPlanId,
                p.SecurityId,
                p.BookingDate,
                p.Amount
            })
            .ToListAsync(ct);

        // Upsert aggregates in memory; rely on unique indexes for consistency across saves
        var periods = new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year };
        foreach (var p in postings)
        {
            if (p.Amount == 0m) { continue; }
            foreach (var period in periods)
            {
                var periodStart = GetPeriodStart(p.BookingDate, period);

                async Task Upsert(Guid? accountId, Guid? contactId, Guid? savingsPlanId, Guid? securityId)
                {
                    var agg = _db.PostingAggregates.Local.FirstOrDefault(x => x.Kind == p.Kind
                        && x.AccountId == accountId
                        && x.ContactId == contactId
                        && x.SavingsPlanId == savingsPlanId
                        && x.SecurityId == securityId
                        && x.Period == period
                        && x.PeriodStart == periodStart);

                    if (agg == null)
                    {
                        agg = await _db.PostingAggregates
                            .FirstOrDefaultAsync(x => x.Kind == p.Kind
                                && x.AccountId == accountId
                                && x.ContactId == contactId
                                && x.SavingsPlanId == savingsPlanId
                                && x.SecurityId == securityId
                                && x.Period == period
                                && x.PeriodStart == periodStart, ct);
                    }

                    if (agg == null)
                    {
                        agg = new PostingAggregate(p.Kind, accountId, contactId, savingsPlanId, securityId, periodStart, period);
                        _db.PostingAggregates.Add(agg);
                    }
                    agg.Add(p.Amount);
                }

                switch (p.Kind)
                {
                    case PostingKind.Bank:
                        await Upsert(p.AccountId, null, null, null);
                        break;
                    case PostingKind.Contact:
                        await Upsert(null, p.ContactId, null, null);
                        break;
                    case PostingKind.SavingsPlan:
                        await Upsert(null, null, p.SavingsPlanId, null);
                        break;
                    case PostingKind.Security:
                        await Upsert(null, null, null, p.SecurityId);
                        break;
                    default:
                        break;
                }
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    private sealed class BackupMeta
    {
        public string Type { get; set; } = string.Empty;
        public int Version { get; set; }
    }
}