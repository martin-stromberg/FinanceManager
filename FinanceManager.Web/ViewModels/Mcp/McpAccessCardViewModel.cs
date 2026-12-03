using FinanceManager.Application.Mcp;
using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.ViewModels.Mcp;

/// <summary>
/// Card view model of a single MCP access (<c>/card/mcp-accesses/{id}</c>). Renders the master
/// data as a generic card record and exposes token rotation, status switches and revocation as
/// ribbon/section actions. Plaintext tokens are never kept on the card — after creation or
/// rotation they are shown exactly once via <see cref="McpTokenDisplayPanel"/>.
/// </summary>
[CardRoute("mcp-accesses")]
public sealed class McpAccessCardViewModel : BaseCardViewModel<(string Key, string Value)>
{
    private readonly IApiClient _api;

    /// <summary>
    /// Initializes a new instance of <see cref="McpAccessCardViewModel"/>.
    /// </summary>
    /// <param name="sp">Service provider used to resolve additional services such as localizer.</param>
    /// <param name="apiClient">API client used to call the MCP management endpoints.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="apiClient"/> is <c>null</c>.</exception>
    public McpAccessCardViewModel(IServiceProvider sp, IApiClient apiClient) : base(sp)
    {
        _api = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    private bool _preserveDraftsOnNextLoad;
    private bool _convergeLevelDependentDraftsOnNextLoad;
    private bool _isSaving;

    /// <inheritdoc />
    public override bool IsSaving => _isSaving;

    /// <summary>
    /// Central draft state of the rights areas (scope matrix, per-row filters, approval
    /// grants). Owned here so the ribbon save/reset orchestrates every area uniformly.
    /// </summary>
    public McpRightsDraftState Drafts { get; }
        = new McpRightsDraftState();

    /// <summary>Whether the card master-data fields hold unsaved pending values.</summary>
    public bool IsCardDirty => base.HasPendingChanges;

    /// <summary>Whether the scope-matrix draft differs from the persisted baseline.</summary>
    public bool IsMatrixDirty => Drafts.IsMatrixDirty;

    /// <summary>Whether any persisted scope row holds a dirty filter draft.</summary>
    public bool IsFiltersDirty => Drafts.IsFiltersDirty;

    /// <summary>Whether the approval-grant draft differs from the persisted baseline.</summary>
    public bool IsGrantsDirty => Drafts.IsGrantsDirty;

    /// <summary>
    /// Aggregated pending state over all four areas (card fields, matrix, filters, grants).
    /// Intentionally hides <see cref="BaseCardViewModel{TKeyValue}.HasPendingChanges"/> (which is
    /// not virtual and only tracks the field-level pending dictionary) after the
    /// <c>SetupCardViewModel</c> pattern.
    /// </summary>
    public new bool HasPendingChanges
        => base.HasPendingChanges || Drafts.IsMatrixDirty || Drafts.IsFiltersDirty || Drafts.IsGrantsDirty;

    /// <summary>Currently loaded access identifier.</summary>
    public Guid AccessId { get; private set; }

    /// <summary>Currently loaded access detail, or <c>null</c> when not loaded.</summary>
    public McpAccessDetailDto? Access { get; private set; }

    /// <summary>Server-side level definitions used to render level names/explanations.</summary>
    public IReadOnlyList<McpAccessLevelDto> Levels { get; private set; } = [];

    /// <summary>UI options of the access management (TLS flag, scope matrix, categories).</summary>
    public McpAccessOptionsDto? Options { get; private set; }

    /// <summary>
    /// Usage overview of this access aggregated from the audit trail (F-0603), or
    /// <see langword="null"/> when not loaded.
    /// </summary>
    public McpAccessUsageDto? Usage { get; private set; }

    /// <summary>
    /// Agent-monitoring view of this access (F-1103): queue depth, pending age and the
    /// 24-hour outcome counters of its requests, or <see langword="null"/> when not loaded.
    /// </summary>
    public McpAccessMonitoringDto? Monitoring { get; private set; }

    /// <summary>
    /// Indicates whether the management API reported <c>Err_Mcp_Disabled</c>; the card then
    /// shows a friendly hint instead of the access data.
    /// </summary>
    public bool IsMcpDisabled { get; private set; }

    /// <summary>
    /// Title shown on the card header; falls back to a localized resource when no access is loaded.
    /// </summary>
    public override string Title => Access?.Name ?? Localizer?["McpAccess_Title"] ?? "MCP access";

    /// <summary>
    /// Initializes the view model for the given id by delegating to <see cref="LoadAsync(Guid)"/>.
    /// </summary>
    /// <param name="id">Identifier of the access to load.</param>
    public override async Task InitializeAsync(Guid id)
    {
        await LoadAsync(id);
    }

    /// <summary>
    /// Loads the access, the level definitions and the UI options. Creation of accesses happens
    /// exclusively through the token wizard (<see cref="McpAccessCreateWizard"/>), so
    /// <see cref="Guid.Empty"/> is not a supported card state.
    /// </summary>
    /// <param name="id">Identifier of the access to load.</param>
    public override async Task LoadAsync(Guid id)
    {
        // Consume the one-shot preserve flag immediately. A failed reload or a user reset must
        // never let a stale flag create phantom drafts during a later unrelated load.
        var preserveDrafts = _preserveDraftsOnNextLoad;
        var convergeLevelDependentDrafts = _convergeLevelDependentDraftsOnNextLoad;
        _preserveDraftsOnNextLoad = false;
        _convergeLevelDependentDraftsOnNextLoad = false;
        Loading = true; SetError(null, null); IsMcpDisabled = false; RaiseStateChanged();
        try
        {
            AccessId = id;
            if (id == Guid.Empty)
            {
                Access = null;
                SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
                return;
            }

            try
            {
                var status = await _api.Mcp_GetStatusAsync();
                IsMcpDisabled = !status.Enabled;
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
            { /* status is best-effort; the detail load reports real failures */ }
            if (IsMcpDisabled)
            {
                Access = null;
                CardRecord = BuildCardRecord(null);
                return;
            }

            var detail = await _api.Mcp_GetAccessAsync(id);
            if (detail is null)
            {
                Access = null;
                SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
            }
            else
            {
                Access = detail;
            }

            try { Levels = await _api.Mcp_GetLevelsAsync(); }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException) { Levels = Array.Empty<McpAccessLevelDto>(); }
            try { Options = await _api.Mcp_GetOptionsAsync(); }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException) { Options = null; }
            try { Usage = Access is null ? null : await _api.Mcp_GetAccessUsageAsync(id); }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException) { Usage = null; }
            try { Monitoring = Access is null ? null : await _api.Mcp_GetAccessMonitoringAsync(id); }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException) { Monitoring = null; }

            if (Access is not null)
            {
                // After a partial save failure the baseline refreshes while the surviving
                // drafts stay dirty unless a successful non-individual level update requires
                // level-dependent matrix/filter drafts to converge; every other load reseeds.
                if (preserveDrafts)
                {
                    Drafts.UpdateBaselinePreservingDrafts(Access, convergeLevelDependentDrafts);
                }
                else
                {
                    Drafts.Reseed(Access);
                }
            }

            CardRecord = BuildCardRecord(Access);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            var (errorCode, errorMessage) = CaptureFreshError(ex);
            if (string.Equals(errorCode, "Err_Mcp_Disabled", StringComparison.Ordinal))
            {
                IsMcpDisabled = true;
            }
            SetError(errorCode, errorMessage);
        }
        finally { Loading = false; RaiseStateChanged(); }
    }

    private string GetPendingText(string labelKey, string? fallback)
    {
        if (_pendingFieldValues.TryGetValue(labelKey, out var v) && v is string s)
        {
            return s;
        }
        return fallback ?? string.Empty;
    }

    private const short IndividualLevelValue = (short)McpAccessLevel.Individuell;

    /// <summary>
    /// Whether the loaded access uses the individually configured level in its persisted state.
    /// </summary>
    public bool IsIndividualLevel
        => Access is not null && Access.Level == IndividualLevelValue;

    /// <summary>
    /// The level of the resulting local draft (persisted value plus a pending card-field edit).
    /// </summary>
    public short ResultingLevel
    {
        get { return ResolvePendingLevel(); }
    }

    /// <summary>
    /// Whether the resulting local draft uses the individually configured level. Visibility and
    /// editability of the rights areas follow this draft value, not only the persisted value.
    /// </summary>
    public bool IsResultingIndividualLevel
        => Access is not null && ResultingLevel == IndividualLevelValue;

    /// <summary>
    /// The approval mode of the resulting local draft (persisted value plus a pending edit).
    /// </summary>
    public short ResultingApprovalMode
    {
        get { return ResolvePendingApprovalMode(); }
    }

    private short ResolvePendingLevel()
    {
        if (Access is null) return (short)McpAccessLevel.Analyse;
        if (_pendingFieldValues.TryGetValue("Mcp_Card_Level", out var lv)
            && lv is string lvText
            && TryParseLocalizedEnum<McpAccessLevel>(lvText, out var parsedLevel))
        {
            return (short)parsedLevel;
        }
        return Access.Level;
    }

    private short ResolvePendingApprovalMode()
    {
        if (Access is null) return (short)McpApprovalMode.PerAction;
        if (_pendingFieldValues.TryGetValue("Mcp_Card_ApprovalMode", out var am)
            && am is string amText
            && TryParseLocalizedEnum<McpApprovalMode>(amText, out var parsed))
        {
            return (short)parsed;
        }
        return Access.ApprovalMode;
    }

    /// <summary>
    /// Parses an enum member from a select value that may hold either the raw member name
    /// or its localized <c>EnumType_{Type}_{Member}</c> display text (the dropdown options
    /// carry the localized names).
    /// </summary>
    /// <typeparam name="TEnum">The enum type to parse.</typeparam>
    /// <param name="text">Raw member name or localized display text.</param>
    /// <param name="value">The parsed member when the parse succeeds.</param>
    /// <returns><see langword="true"/> when the text maps to a defined member.</returns>
    private bool TryParseLocalizedEnum<TEnum>(string text, out TEnum value) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(text, ignoreCase: true, out var parsed))
        {
            value = parsed;
            return true;
        }
        foreach (var v in Enum.GetValues<TEnum>())
        {
            var val = Localizer?[$"EnumType_{typeof(TEnum).Name}_{v}"];
            if (val is not null && !val.ResourceNotFound
                && string.Equals(val.Value, text, StringComparison.OrdinalIgnoreCase))
            {
                value = v;
                return true;
            }
        }
        value = default;
        return false;
    }

    private DateTime? ResolvePendingExpiresUtc()
    {
        if (Access is null) return null;
        if (_pendingFieldValues.TryGetValue("Mcp_Card_ExpiresUtc", out var ex) && ex is string exText)
        {
            return DateTime.TryParse(exText, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var parsed)
                ? parsed
                : null;
        }
        return Access.ExpiresUtc;
    }

    /// <summary>
    /// Switches a standard-level access to <see cref="McpAccessLevel.Individuell"/> and seeds
    /// the persisted profile with the previously effective tuples ("Von Vorlage anpassen",
    /// ui-konzept.md §4.3.2). Pending master-data edits are carried into the same update so
    /// they are not silently dropped. The effective rights are identical right after the
    /// switch — the seeded template equals the derived profile.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the access is now individually configured.</returns>
    public async Task<bool> StartIndividualEditAsync(CancellationToken ct = default)
    {
        if (Access is null) return false;
        if (IsIndividualLevel) return true;
        if (_isSaving) return false;

        _isSaving = true;
        RaiseStateChanged();
        try
        {
            // The special case persists pending master-data values in the same update — a
            // pending PreApproved approval mode is security-relevant and requires the same
            // central critical confirmation SaveAsync enforces for the identical resulting
            // state. Build the seed snapshot first and evaluate exactly its tuple set: a dirty
            // matrix draft can diverge in the supported conflict state and must never weaken
            // the confirmation for the profile that is actually persisted. A rejection aborts
            // before the first API call.
            var seedRows = Access.EffectiveScopes
                .Select(s => new McpAccessScopeDto(Guid.Empty, s.DataType, s.Right,
                    s.AccountTypesCsv, s.ContactCategoryIdsCsv, s.SecurityCategoryIdsCsv,
                    s.SavingsPlanCategoryIdsCsv, s.AttachmentCategoryIdsCsv))
                .ToList();
            var seedTuples = seedRows
                .Select(s => ((McpDataType)s.DataType, (McpRightKind)s.Right))
                .ToHashSet();
            if (!await ConfirmPreApprovedSwitchAsync(
                    (short)McpAccessLevel.Individuell,
                    Access.ApprovalMode,
                    ResolvePendingApprovalMode(),
                    seedTuples,
                    ct))
            {
                return false;
            }

            var transmittedPendingValues = CreateTransmittedIndividualEditPendingSnapshot();
            var request = new McpAccessUpdateRequest(
                Name: GetPendingText("Mcp_Card_Name", Access.Name),
                Description: GetPendingText("Mcp_Card_Description", Access.Description),
                Level: (short)McpAccessLevel.Individuell,
                ApprovalMode: ResolvePendingApprovalMode(),
                ExpiresUtc: ResolvePendingExpiresUtc(),
                AllowedIpRanges: GetPendingText("Mcp_Card_AllowedIpRanges", Access.AllowedIpRanges));
            if (!await _api.Mcp_UpdateAccessAsync(Access.Id, request, ct))
            {
                SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
                return false;
            }

            // The master-data update is persisted from here on. Drop the transmitted pending
            // values snapshot-aware immediately so a failing seeding step cannot resurrect them
            // as phantom drafts.
            RemovePendingValuesIfUnchanged(transmittedPendingValues);

            // Seed the persisted profile with exactly the snapshot evaluated above — the matrix
            // editor starts from the template's profile (berechtigungsmodell.md §3.2).
            var accessId = Access.Id;
            var seeded = await _api.Mcp_SetScopesAsync(accessId, new McpScopeSetRequest(seedRows), ct);
            if (!seeded)
            {
                // Partial state: the level switch persisted while the profile seeding reported
                // the contractual not-found. The partial-success claim „already persisted areas
                // are effective" is only truthful when a fresh reload verifiably proves the
                // overall record still exists — otherwise the error the reload itself produced
                // (Err_NotFound for a vanished record, the fresh failure message for a failed
                // reload) remains authoritative.
                _preserveDraftsOnNextLoad = true;
                if (await ReloadVerifiedAsync(accessId))
                {
                    SetPartialFailureError(LocalizedAreaName("Mcp_Section_RightsMatrix"));
                }
                else if (LastErrorCode is null && LastError is null)
                {
                    SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
                }
                return false;
            }

            // Level and seeding do not alter the grant baseline; grant drafts therefore remain
            // fachlich valid and must not be silently discarded by the reload.
            _preserveDraftsOnNextLoad = true;
            await LoadAsync(Access.Id);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            // The level may already be Individuell while the seeding failed — the access then
            // grants nothing (restrictive direction). Reload so the card reflects the real
            // state, then surface the error for a retry.
            _preserveDraftsOnNextLoad = true;
            try { await LoadAsync(Access.Id); }
            catch (Exception loadEx) when (loadEx is not OperationCanceledException and not ApiAuthenticationRequiredException)
            {
                // keep the original error
            }
            var (errorCode, errorMessage) = CaptureFreshError(ex);
            SetError(errorCode, errorMessage);
            return false;
        }
        finally
        {
            _isSaving = false;
            RaiseStateChanged();
        }
    }

    private Dictionary<string, object?> CreateTransmittedIndividualEditPendingSnapshot()
    {
        var snapshot = new Dictionary<string, object?>(_pendingFieldValues, StringComparer.Ordinal);
        foreach (var key in snapshot.Keys.ToList())
        {
            var value = snapshot[key];
            var transmitted = key switch
            {
                "Mcp_Card_Name" or "Mcp_Card_Description" or "Mcp_Card_AllowedIpRanges"
                    => value is string,
                "Mcp_Card_ExpiresUtc"
                    => value is string,
                "Mcp_Card_ApprovalMode"
                    => value is string approvalText
                        && TryParseLocalizedEnum<McpApprovalMode>(approvalText, out _),
                "Mcp_Card_Level"
                    => value is string levelText
                        && TryParseLocalizedEnum<McpAccessLevel>(levelText, out var pendingLevel)
                        && pendingLevel == McpAccessLevel.Individuell,
                _ => false
            };
            if (!transmitted)
            {
                snapshot.Remove(key);
            }
        }
        return snapshot;
    }

    /// <summary>
    /// Toggles one scope-matrix cell in the central draft state (read implication applied by
    /// the draft state). Nothing persists until the ribbon save runs.
    /// </summary>
    /// <param name="dataType">Data type of the cell.</param>
    /// <param name="right">Right kind of the cell.</param>
    public void ToggleScopeCell(McpDataType dataType, McpRightKind right)
    {
        if (IsSaving) return;
        Drafts.ToggleScopeCell(dataType, right);
        RaiseStateChanged();
    }

    /// <summary>
    /// Toggles one filter value of one dimension of a persisted scope row in the central
    /// draft state. Nothing persists until the ribbon save runs.
    /// </summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <param name="dimension">Filter dimension name.</param>
    /// <param name="value">The value to toggle.</param>
    public void ToggleScopeFilter(Guid scopeId, string dimension, string value)
    {
        if (IsSaving) return;
        Drafts.ToggleFilter(scopeId, dimension, value);
        RaiseStateChanged();
    }

    /// <summary>
    /// Toggles one approval-grant cell in the central draft state. Nothing persists until
    /// the ribbon save runs.
    /// </summary>
    /// <param name="dataType">Data type of the cell.</param>
    /// <param name="right">Right kind of the cell.</param>
    public void ToggleGrantCell(McpDataType dataType, McpRightKind right)
    {
        if (IsSaving) return;
        Drafts.ToggleGrantCell(dataType, right);
        RaiseStateChanged();
    }

    /// <summary>
    /// Central save orchestration of every dirty area. The method first freezes every input in
    /// an immutable snapshot, rejects unresolvable conflicts before the first API call, runs all
    /// confirmations against that snapshot and then persists the snapshot in a fixed order.
    /// Inputs are locked for the duration of the operation; pending values edited again after the
    /// snapshot are never silently discarded.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when every dirty area was persisted.</returns>
    /// <exception cref="OperationCanceledException">Propagated when the operation is cancelled — cancellation is never converted into a fachlicher Bereichsfehler.</exception>
    /// <exception cref="ApiAuthenticationRequiredException">Propagated so the authentication redirect machinery can handle the expired session.</exception>
    public async Task<bool> SaveAsync(CancellationToken ct = default)
    {
        if (Access is null) return false;
        if (_isSaving) return false;
        if (!HasPendingChanges) return true;

        _isSaving = true;
        RaiseStateChanged();
        try
        {
            var snapshot = CreateSaveSnapshot();
            if (HasUnresolvableLevelConflict(snapshot))
            {
                SetError("Err_Mcp_ConflictingDrafts",
                    Localizer?["Mcp_SaveConflict_LevelDowngrade"].Value ?? "Mcp_SaveConflict_LevelDowngrade");
                return false;
            }
            if (HasUnresolvableGrantConflict(snapshot))
            {
                SetError("Err_Mcp_ConflictingDrafts",
                    Localizer?["Mcp_SaveConflict_ApprovalMode"].Value ?? "Mcp_SaveConflict_ApprovalMode");
                return false;
            }

            if (!await ConfirmSaveAsync(snapshot, ct))
            {
                return false;
            }

            var progress = new SaveProgress();
            if (!await PersistCardUpdateAsync(snapshot, progress, ct))
            {
                return false;
            }
            if (!await PersistScopesAsync(snapshot, progress, ct))
            {
                return false;
            }
            if (!await PersistFiltersAsync(snapshot, progress, ct))
            {
                return false;
            }
            if (!await PersistGrantsAsync(snapshot, progress, ct))
            {
                return false;
            }

            await LoadAsync(snapshot.AccessId);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            SetError(_api.LastErrorCode, _api.LastError ?? ex.Message);
            return false;
        }
        finally
        {
            _isSaving = false;
            RaiseStateChanged();
        }
    }

    /// <summary>
    /// Runs one exclusive multi-step write operation (token rotation, status switch, revocation)
    /// under the same busy lock as the central save: while the operation — including its
    /// confirmation — is in flight, saves, other immediate actions and inputs are blocked in
    /// both directions, so no parallel writes or reloads interleave.
    /// </summary>
    /// <param name="operation">The operation to run inside the exclusive region.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The operation result.</returns>
    private async Task<bool> RunExclusiveOperationAsync(Func<CancellationToken, Task<bool>> operation, CancellationToken ct)
    {
        _isSaving = true;
        RaiseStateChanged();
        try
        {
            return await operation(ct);
        }
        finally
        {
            _isSaving = false;
            RaiseStateChanged();
        }
    }

    private sealed class SaveSnapshot
    {
        public Guid AccessId { get; init; }
        public short PersistedLevel { get; init; }
        public short PersistedApprovalMode { get; init; }
        public McpAccessUpdateRequest UpdateRequest { get; init; } = null!;
        public Dictionary<string, object?> PendingFields { get; init; } = new(StringComparer.Ordinal);
        public bool CardDirty { get; init; }
        public bool MatrixDirty { get; init; }
        public bool FiltersDirty { get; init; }
        public bool GrantsDirty { get; init; }
        public bool SwitchToIndividual { get; init; }
        public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> MatrixDraft { get; init; }
            = new HashSet<(McpDataType, McpRightKind)>();
        public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> PersistedScopeTuples { get; init; }
            = new HashSet<(McpDataType, McpRightKind)>();
        public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> GrantDraft { get; init; }
            = new HashSet<(McpDataType, McpRightKind)>();
        public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> PersistedGrantTuples { get; init; }
            = new HashSet<(McpDataType, McpRightKind)>();
        public IReadOnlyList<McpAccessScopeDto> ScopeRows { get; init; } = Array.Empty<McpAccessScopeDto>();
        public IReadOnlyList<Guid> DirtyFilterScopeIds { get; init; } = Array.Empty<Guid>();
        public IReadOnlyDictionary<Guid, McpFilterSetRequest> FilterRequests { get; init; }
            = new Dictionary<Guid, McpFilterSetRequest>();
        public IReadOnlyDictionary<Guid, string> FilterRowNames { get; init; }
            = new Dictionary<Guid, string>();
        public IReadOnlyList<McpAccessApprovalGrantDto> GrantRows { get; init; } = Array.Empty<McpAccessApprovalGrantDto>();
    }

    private SaveSnapshot CreateSaveSnapshot()
    {
        var access = Access!;
        var level = ResolvePendingLevel();
        var approvalMode = ResolvePendingApprovalMode();
        var expiresUtc = ResolvePendingExpiresUtc();
        var request = new McpAccessUpdateRequest(
            Name: GetPendingText("Mcp_Card_Name", access.Name),
            Description: GetPendingText("Mcp_Card_Description", access.Description),
            Level: level,
            ApprovalMode: approvalMode,
            ExpiresUtc: expiresUtc,
            AllowedIpRanges: GetPendingText("Mcp_Card_AllowedIpRanges", access.AllowedIpRanges));
        var dirtyFilterIds = Drafts.GetDirtyFilterScopeIds();
        var filterRequests = dirtyFilterIds.ToDictionary(id => id, id => Drafts.BuildFilterRequest(id));
        var filterRowNames = dirtyFilterIds.ToDictionary(id => id, id =>
        {
            var row = Drafts.GetBaselineRow(id);
            return row is null
                ? id.ToString()
                : $"{McpAccessText.DataType(Localizer!, row.DataType)} — {McpAccessText.RightKind(Localizer!, row.Right)}";
        });

        return new SaveSnapshot
        {
            AccessId = access.Id,
            PersistedLevel = access.Level,
            PersistedApprovalMode = access.ApprovalMode,
            UpdateRequest = request,
            PendingFields = new Dictionary<string, object?>(_pendingFieldValues, StringComparer.Ordinal),
            CardDirty = IsCardDirty,
            MatrixDirty = Drafts.IsMatrixDirty,
            FiltersDirty = Drafts.IsFiltersDirty,
            GrantsDirty = Drafts.IsGrantsDirty,
            SwitchToIndividual = (McpAccessLevel)level == McpAccessLevel.Individuell
                && (McpAccessLevel)access.Level != McpAccessLevel.Individuell,
            MatrixDraft = Drafts.MatrixDraft.ToHashSet(),
            PersistedScopeTuples = access.EffectiveScopes
                .Select(s => ((McpDataType)s.DataType, (McpRightKind)s.Right))
                .ToHashSet(),
            GrantDraft = Drafts.GrantDraft.ToHashSet(),
            PersistedGrantTuples = access.ApprovalGrants
                .Select(g => ((McpDataType)g.DataType, (McpRightKind)g.Right))
                .ToHashSet(),
            ScopeRows = Drafts.BuildScopeRows(),
            DirtyFilterScopeIds = dirtyFilterIds,
            FilterRequests = filterRequests,
            FilterRowNames = filterRowNames,
            GrantRows = Drafts.BuildGrantDtos()
        };
    }

    private static bool HasUnresolvableLevelConflict(SaveSnapshot snapshot)
        => (McpAccessLevel)snapshot.UpdateRequest.Level != McpAccessLevel.Individuell
            && (snapshot.MatrixDirty || snapshot.FiltersDirty);

    private static bool HasUnresolvableGrantConflict(SaveSnapshot snapshot)
        => (McpApprovalMode)snapshot.UpdateRequest.ApprovalMode != McpApprovalMode.Granular
            && snapshot.GrantsDirty;

    /// <summary>
    /// Runs every security confirmation against the immutable save snapshot in the fixed order
    /// level downgrade, scope expansion, grant hardening, pre-approved switch. Any rejection
    /// aborts before the first API call.
    /// </summary>
    /// <param name="snapshot">Immutable save snapshot used for all confirmation checks.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when every required confirmation was accepted; otherwise <c>false</c>.</returns>
    private async Task<bool> ConfirmSaveAsync(SaveSnapshot snapshot, CancellationToken ct)
    {
        if (snapshot.UpdateRequest.Level < snapshot.PersistedLevel)
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpLevelDowngrade_Title",
                MessageResourceKey: "Confirmation_McpLevelDowngrade_Message",
                Severity: ConfirmationSeverity.Warning), ct);
            if (!confirmed) return false;
        }

        if (snapshot.MatrixDirty
            && snapshot.MatrixDraft.Any(t => !snapshot.PersistedScopeTuples.Contains(t)))
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpScopeExpand_Title",
                MessageResourceKey: "Confirmation_McpScopeExpand_Message",
                Severity: ConfirmationSeverity.Warning), ct);
            if (!confirmed) return false;
        }

        if (snapshot.GrantsDirty)
        {
            var added = snapshot.GrantDraft.Where(t => !snapshot.PersistedGrantTuples.Contains(t)).ToList();
            if (added.Any(g => g.DataType == McpDataType.Administration
                    && g.Right is McpRightKind.Modify or McpRightKind.Create))
            {
                var confirmed = await ConfirmationService.ConfirmAsync(new(
                    TitleResourceKey: "Confirmation_McpGrantAdminWrite_Title",
                    MessageResourceKey: "Confirmation_McpGrantAdminWrite_Message",
                    Severity: ConfirmationSeverity.Critical), ct);
                if (!confirmed) return false;
            }
            else if (added.Any(g => g.Right is McpRightKind.Complete or McpRightKind.Modify
                    or McpRightKind.Create))
            {
                var confirmed = await ConfirmationService.ConfirmAsync(new(
                    TitleResourceKey: "Confirmation_McpGrantWrite_Title",
                    MessageResourceKey: "Confirmation_McpGrantWrite_Message",
                    Severity: ConfirmationSeverity.Warning), ct);
                if (!confirmed) return false;
            }
        }

        if (!await ConfirmPreApprovedSwitchAsync(
                snapshot.UpdateRequest.Level,
                snapshot.PersistedApprovalMode,
                snapshot.UpdateRequest.ApprovalMode,
                snapshot.MatrixDraft,
                ct))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Shared security confirmation of the pre-approved switch, used by both write paths
    /// (<see cref="SaveAsync"/> and <see cref="StartIndividualEditAsync"/>): switching the
    /// approval mode to <see cref="McpApprovalMode.PreApproved"/> while the resulting scope
    /// profile grants booking or deletion requires the critical confirmation
    /// <c>Confirmation_McpPreApproved_*</c>. Any rejection aborts before the first API call.
    /// </summary>
    /// <param name="resultingLevel">The access level being persisted.</param>
    /// <param name="persistedApprovalMode">The currently persisted approval mode.</param>
    /// <param name="resultingApprovalMode">The approval mode being persisted.</param>
    /// <param name="resultingScopeTuples">The immutable tuple snapshot of the resulting profile.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when no confirmation is required or the user confirmed.</returns>
    private async Task<bool> ConfirmPreApprovedSwitchAsync(
        short resultingLevel,
        short persistedApprovalMode,
        short resultingApprovalMode,
        IReadOnlySet<(McpDataType DataType, McpRightKind Right)> resultingScopeTuples,
        CancellationToken ct)
    {
        if (resultingApprovalMode == (short)McpApprovalMode.PreApproved
            && persistedApprovalMode != (short)McpApprovalMode.PreApproved
            && ResultingProfileGrantsBookOrDelete(resultingLevel, resultingScopeTuples))
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpPreApproved_Title",
                MessageResourceKey: "Confirmation_McpPreApproved_Message",
                Severity: ConfirmationSeverity.Critical), ct);
            if (!confirmed) return false;
        }
        return true;
    }

    /// <summary>
    /// Tracks whether at least one persistence step (or filter row) of the current save has
    /// already been written successfully. Only then may a failure be reported as a partial
    /// success — a failure of the first actually executed step is a normal error because the
    /// "already persisted areas are effective" claim would be objectively false.
    /// </summary>
    private sealed class SaveProgress
    {
        public bool AnyStepPersisted { get; set; }
    }

    private async Task<bool> PersistCardUpdateAsync(SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        if (!snapshot.CardDirty && !snapshot.SwitchToIndividual)
        {
            return true;
        }

        bool ok;
        try
        {
            ok = await _api.Mcp_UpdateAccessAsync(snapshot.AccessId, snapshot.UpdateRequest, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            // Failure at the first step is no partial success — nothing persisted. The error
            // capture follows the same freshness rule as TryStepAsync: only response-related
            // failures may use the API error details, transport failures use their own message.
            var (errorCode, errorMessage) = CaptureFreshError(ex);
            SetError(errorCode, errorMessage);
            return false;
        }
        if (!ok)
        {
            SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
            return false;
        }

        // Drop only values that are still exactly the values persisted from the snapshot. A
        // later edit belongs to the next save cycle and must survive this operation.
        RemovePendingValuesIfUnchanged(snapshot.PendingFields);
        progress.AnyStepPersisted = true;
        return true;
    }

    private async Task<bool> PersistScopesAsync(SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        if (!snapshot.MatrixDirty && !snapshot.SwitchToIndividual)
        {
            return true;
        }

        var result = await TryStepAsync(() => _api.Mcp_SetScopesAsync(
            snapshot.AccessId, new McpScopeSetRequest(snapshot.ScopeRows), ct));
        if (result.Outcome != StepOutcome.Success)
        {
            await FailStepAsync(LocalizedAreaName("Mcp_Section_RightsMatrix"), result, snapshot, progress, ct);
            return false;
        }
        progress.AnyStepPersisted = true;
        return true;
    }

    private async Task<bool> PersistFiltersAsync(SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        // When the matrix was written the filter CSVs already travelled inside its rows.
        if (snapshot.MatrixDirty || snapshot.SwitchToIndividual || !snapshot.FiltersDirty)
        {
            return true;
        }

        foreach (var scopeId in snapshot.DirtyFilterScopeIds)
        {
            var result = await TryStepAsync(() => _api.Mcp_SetFiltersAsync(
                snapshot.AccessId, scopeId, snapshot.FilterRequests[scopeId], ct));
            if (result.Outcome != StepOutcome.Success)
            {
                var rowName = snapshot.FilterRowNames.TryGetValue(scopeId, out var name) ? name : scopeId.ToString();
                await FailStepAsync($"{LocalizedAreaName("Mcp_Section_Filters")} ({rowName})", result, snapshot, progress, ct);
                return false;
            }
            progress.AnyStepPersisted = true;
        }
        return true;
    }

    private async Task<bool> PersistGrantsAsync(SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        if (!snapshot.GrantsDirty)
        {
            return true;
        }

        var result = await TryStepAsync(() => _api.Mcp_SetApprovalGrantsAsync(
            snapshot.AccessId, new McpApprovalGrantSetRequest(snapshot.GrantRows), ct));
        if (result.Outcome != StepOutcome.Success)
        {
            await FailStepAsync(LocalizedAreaName("Mcp_Grants_Title"), result, snapshot, progress, ct);
            return false;
        }
        progress.AnyStepPersisted = true;
        return true;
    }

    /// <summary>
    /// Outcome of one persistence step. The write endpoints contractually return
    /// <c>false</c> exactly when the addressed record is not found — a meaningfully different
    /// situation than a real API/processing failure (exception) — so the two must not be
    /// collapsed onto a single boolean.
    /// </summary>
    private enum StepOutcome
    {
        Success,
        NotFound,
        Failure
    }

    /// <summary>
    /// Result of one persistence step: the outcome plus the error information captured fresh
    /// at the moment of failure. Capturing inside the step execution prevents stale
    /// <c>IApiClient.LastError</c> values of earlier unrelated operations from leaking into
    /// the report.
    /// </summary>
    private readonly struct StepResult
    {
        public StepResult(StepOutcome outcome, string? errorCode, string? errorMessage)
        {
            Outcome = outcome;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public StepOutcome Outcome { get; }
        public string? ErrorCode { get; }
        public string? ErrorMessage { get; }
    }

    /// <summary>
    /// Reports a failed persistence step. A NotFound outcome is never reported as a partial
    /// success without verification: when earlier steps persisted, the real state is reloaded
    /// first and the partial-success claim is only produced when the overall record verifiably
    /// still exists — otherwise the notfound-specific error is authoritative. A failure of the
    /// first executed step (nothing persisted) is a normal error without the false
    /// partial-success claim and without a reload, because the server state still matches the
    /// baseline the surviving drafts are built against.
    /// </summary>
    /// <param name="failedArea">Stable machine-readable area key of the failed step.</param>
    /// <param name="result">Fresh result classification of the failed step.</param>
    /// <param name="snapshot">Immutable save snapshot of the current save operation.</param>
    /// <param name="progress">Progress of already completed persistence steps.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task FailStepAsync(string failedArea, StepResult result, SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        if (result.Outcome == StepOutcome.NotFound)
        {
            await FailNotFoundStepAsync(failedArea, snapshot, progress, ct);
            return;
        }
        if (progress.AnyStepPersisted)
        {
            await FailPartialAsync(failedArea, snapshot, ct);
            return;
        }
        SetError(result.ErrorCode,
            result.ErrorMessage ?? Localizer?["Err_Save"].Value ?? failedArea);
        RaiseStateChanged();
    }

    /// <summary>
    /// NotFound handling of a failed step: the addressed access — or a single scope row — no
    /// longer exists. When nothing persisted yet, the notfound-specific error is reported
    /// directly. When earlier steps persisted, the real state is reloaded first: only when the
    /// overall record verifiably still exists are the already persisted areas effective and the
    /// partial-success message permissible; a vanished record voids their effectiveness, so the
    /// notfound error is reported instead of a false Wirksamkeitsbehauptung.
    /// </summary>
    /// <param name="failedArea">Stable machine-readable area key of the failed step.</param>
    /// <param name="snapshot">Immutable save snapshot of the current save operation.</param>
    /// <param name="progress">Progress of already completed persistence steps.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task FailNotFoundStepAsync(string failedArea, SaveSnapshot snapshot, SaveProgress progress, CancellationToken ct)
    {
        if (!progress.AnyStepPersisted)
        {
            SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
            RaiseStateChanged();
            return;
        }

        ApplyPartialReloadFlags(snapshot);
        if (await ReloadVerifiedAsync(snapshot.AccessId))
        {
            // The overall record verifiably still exists because the detail was freshly loaded
            // after the invalidation — the already persisted areas are effective, so the
            // partial-success message naming the failed area is truthful.
            SetPartialFailureError(failedArea);
            return;
        }
        SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
        RaiseStateChanged();
    }

    /// <summary>
    /// Reloads the access detail for verification purposes. The previously loaded detail is
    /// invalidated before the reload because <see cref="LoadAsync(Guid)"/> deliberately
    /// converts load failures into an error state instead of throwing; without this reset a
    /// failed verification reload would leave the stale detail in place and falsely count as
    /// an existence/baseline proof.
    /// </summary>
    /// <param name="accessId">Identifier of the access to reload.</param>
    /// <returns><c>true</c> only when a fresh detail of the same id was loaded; <c>false</c> when the record is gone or the reload failed — in both cases <see cref="Access"/> stays <c>null</c> and the error state produced by the reload itself describes the cause.</returns>
    private async Task<bool> ReloadVerifiedAsync(Guid accessId)
    {
        Access = null;
        try { await LoadAsync(accessId); }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        { /* the error state produced by the reload or the caller is authoritative */ }
        return Access is not null && Access.Id == accessId;
    }

    private void ApplyPartialReloadFlags(SaveSnapshot snapshot)
    {
        // When the card update has already successfully persisted a level change to a
        // non-individual level, matrix/filter drafts belong to the old level-dependent world.
        // Keeping them against the new standard-profile baseline would create an unresolvable
        // dirty loop, so those areas converge while level-independent grant drafts survive.
        var cardUpdateSucceeded = snapshot.CardDirty || snapshot.SwitchToIndividual;
        var levelChangedToNonIndividual = cardUpdateSucceeded
            && snapshot.UpdateRequest.Level != snapshot.PersistedLevel
            && (McpAccessLevel)snapshot.UpdateRequest.Level != McpAccessLevel.Individuell;
        _preserveDraftsOnNextLoad = true;
        _convergeLevelDependentDraftsOnNextLoad = levelChangedToNonIndividual;
    }

    private void SetPartialFailureError(string failedArea)
    {
        var template = Localizer?["Mcp_SavePartialFailure_Message"];
        var text = template is null || template.ResourceNotFound
            ? "Mcp_SavePartialFailure_Message"
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, template.Value, failedArea);
        SetError("Err_Mcp_PartialSave", text);
        RaiseStateChanged();
    }

    // Captures the error information of a freshly caught exception. Only a
    // HttpRequestException carrying a response status is response-related; in
    // that case the client captured the response details before throwing and
    // IApiClient.LastError/LastErrorCode belong to this failure. Transport
    // failures (no response/status) and every other exception must use their own message —
    // the client error state may still describe an older, unrelated response.
    private (string? ErrorCode, string ErrorMessage) CaptureFreshError(Exception ex)
    {
        var responseRelated = ex is HttpRequestException { StatusCode: not null };
        var errorCode = responseRelated ? _api.LastErrorCode : null;
        var errorMessage = responseRelated ? _api.LastError ?? ex.Message : ex.Message;
        return (errorCode, errorMessage);
    }

    private async Task<StepResult> TryStepAsync(Func<Task<bool>> step)
    {
        try
        {
            if (await step())
            {
                return new StepResult(StepOutcome.Success, null, null);
            }
            // false is the contractual NotFound of the write endpoints — the API client does
            // not set LastError in that case, so a notfound-specific result is produced here
            // instead of reusing potentially stale error state.
            return new StepResult(StepOutcome.NotFound, "Err_NotFound", null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            var (errorCode, errorMessage) = CaptureFreshError(ex);
            System.Diagnostics.Debug.WriteLine($"MCP save step failed: {ex}");
            return new StepResult(StepOutcome.Failure, errorCode, errorMessage);
        }
    }

    private string LocalizedAreaName(string resourceKey)
    {
        var value = Localizer?[resourceKey];
        return value is null || value.ResourceNotFound ? resourceKey : value.Value;
    }

    /// <summary>
    /// Partial-failure handling: reloads the card with a refreshed baseline while keeping the
    /// surviving drafts dirty, then shows the localized partial-failure message naming the
    /// failed area. Already persisted areas converge because their drafts then match the
    /// baseline; the save can be retried (all endpoints replace fully) or reset. The
    /// retry-safe claim is only produced when the baseline was verifiably refreshed — when
    /// the reload itself fails, <see cref="Access"/> stays <c>null</c> (blocking a retry with
    /// stale level/mode values) and a clear localized reload failure is reported instead.
    /// </summary>
    /// <param name="failedArea">Localized name of the failed area or filter row.</param>
    /// <param name="snapshot">The immutable save snapshot whose earlier steps have succeeded.</param>
    /// <param name="ct">Cancellation token.</param>
    private async Task FailPartialAsync(string failedArea, SaveSnapshot snapshot, CancellationToken ct)
    {
        ApplyPartialReloadFlags(snapshot);
        if (await ReloadVerifiedAsync(snapshot.AccessId))
        {
            // The baseline was verifiably refreshed: already persisted areas converge because
            // their drafts then match the baseline, and the retry-safe claim of the
            // partial-failure message is truthful.
            SetPartialFailureError(failedArea);
            return;
        }

        // The baseline could not be refreshed — Access stays null, so a retry of Save is
        // blocked and cannot fall back to stale level/mode values. The pauschale retry-safe
        // claim must not be shown; instead a clear reload failure is reported.
        var template = Localizer?["Mcp_SaveReloadFailure_Message"];
        var text = template is null || template.ResourceNotFound
            ? "Mcp_SaveReloadFailure_Message"
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, template.Value, failedArea);
        SetError("Err_Mcp_ReloadFailed", text);
        RaiseStateChanged();
    }

    /// <summary>
    /// Determines whether the scope profile that results from persisting
    /// <paramref name="level"/> grants booking or deletion. Standard levels derive their
    /// profile from <see cref="McpLevelProfiles"/> (the server clears persisted rows on the
    /// update); the individual level evaluates the caller-supplied immutable tuple snapshot
    /// that the current write path will actually persist.
    /// </summary>
    /// <param name="level">The access level being saved.</param>
    /// <param name="scopeTuples">The immutable tuple snapshot of the resulting individual profile.</param>
    /// <returns><c>true</c> when the resulting profile contains Book or Delete tuples.</returns>
    private bool ResultingProfileGrantsBookOrDelete(
        short level,
        IReadOnlySet<(McpDataType DataType, McpRightKind Right)> scopeTuples)
    {
        if ((McpAccessLevel)level == McpAccessLevel.Individuell)
        {
            // Individuell keeps the rows represented by the immutable tuple snapshot — either
            // the unchanged effective profile, the pending matrix draft of a central save or
            // the exact seed snapshot of the individual-edit special case.
            return scopeTuples.Any(t => t.Right is McpRightKind.Book or McpRightKind.Delete);
        }
        return McpLevelProfiles.GetDefaultScopes((McpAccessLevel)level, IsCurrentUserAdmin)
            .Any(t => t.Right is McpRightKind.Book or McpRightKind.Delete);
    }

    /// <summary>
    /// Whether the signed-in user carries the admin role — resolved from the same
    /// <see cref="FinanceManager.Application.ICurrentUserService"/> the other MCP views use
    /// (absent service ⇒ restrictive <see langword="false"/>).
    /// </summary>
    /// <value><see langword="true"/> when the signed-in user is an administrator.</value>
    private bool IsCurrentUserAdmin
        => ServiceProvider.GetService(typeof(FinanceManager.Application.ICurrentUserService))
            is FinanceManager.Application.ICurrentUserService cu && cu.IsAdmin;

    /// <summary>
    /// Rotates the token after a high-severity confirmation; the new plaintext token is shown
    /// exactly once via the <see cref="McpTokenDisplayPanel"/> overlay.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when rotation succeeded.</returns>
    public async Task<bool> RotateTokenAsync(CancellationToken ct = default)
    {
        if (Access is null || IsSaving) return false;
        return await RunExclusiveOperationAsync(async innerCt =>
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpRotate_Title",
                MessageResourceKey: "Confirmation_McpRotate_Message",
                Severity: ConfirmationSeverity.Critical), innerCt);
            if (!confirmed) return false;

            try
            {
                var rotated = await _api.Mcp_RotateTokenAsync(Access!.Id, innerCt);
                if (rotated is null)
                {
                    SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
                    return false;
                }

                var parms = new Dictionary<string, object?>
                {
                    ["PlainTextToken"] = rotated.PlainTextToken,
                    ["OverlayTitle"] = Localizer?["McpToken_Title_Rotated"].Value
                };
                RaiseUiActionRequested("ShowToken", new UiOverlaySpec(typeof(McpTokenDisplayPanel), parms));
                // Token rotation does not change the rights baseline; local rights drafts remain
                // fachlich valid and survive the reload.
                _preserveDraftsOnNextLoad = true;
                await LoadAsync(Access!.Id);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
            {
                SetError(_api.LastErrorCode, _api.LastError ?? ex.Message);
                return false;
            }
        }, ct);
    }

    /// <summary>
    /// Activates a deactivated access (confirmed via <see cref="IConfirmationService"/>).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the access was activated.</returns>
    public async Task<bool> ActivateAsync(CancellationToken ct = default)
    {
        if (Access is null || IsSaving) return false;
        return await RunExclusiveOperationAsync(async innerCt =>
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpActivate_Title",
                MessageResourceKey: "Confirmation_McpActivate_Message",
                Severity: ConfirmationSeverity.Default), innerCt);
            if (!confirmed) return false;
            return await ChangeStatusAsync(activate: true, innerCt);
        }, ct);
    }

    /// <summary>
    /// Deactivates the access (confirmed, high severity — running client sessions are rejected immediately).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the access was deactivated.</returns>
    public async Task<bool> DeactivateAsync(CancellationToken ct = default)
    {
        if (Access is null || IsSaving) return false;
        return await RunExclusiveOperationAsync(async innerCt =>
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpDeactivate_Title",
                MessageResourceKey: "Confirmation_McpDeactivate_Message",
                Severity: ConfirmationSeverity.Critical), innerCt);
            if (!confirmed) return false;
            return await ChangeStatusAsync(activate: false, innerCt);
        }, ct);
    }

    private async Task<bool> ChangeStatusAsync(bool activate, CancellationToken ct)
    {
        try
        {
            var ok = activate
                ? await _api.Mcp_ActivateAccessAsync(Access!.Id, ct)
                : await _api.Mcp_DeactivateAccessAsync(Access!.Id, ct);
            if (!ok)
            {
                SetError("Err_NotFound", Localizer?["Err_NotFound"].Value ?? "Not found");
                return false;
            }
            // Activation state does not change the rights baseline; preserve local drafts.
            _preserveDraftsOnNextLoad = true;
            await LoadAsync(Access!.Id);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
        {
            SetError(_api.LastErrorCode, _api.LastError ?? ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Revokes (deletes) the access after a critical confirmation. On success the card page
    /// navigates back to the list.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the access was revoked.</returns>
    public async Task<bool> RevokeAsync(CancellationToken ct = default)
    {
        if (Access is null || IsSaving) return false;
        return await RunExclusiveOperationAsync(async innerCt =>
        {
            var confirmed = await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_McpRevoke_Title",
                MessageResourceKey: "Confirmation_McpRevoke_Message",
                Severity: ConfirmationSeverity.Critical), innerCt);
            if (!confirmed) return false;

            try
            {
                var ok = await _api.Mcp_RevokeAccessAsync(Access!.Id, reason: null, innerCt);
                if (ok)
                {
                    RaiseUiActionRequested("Deleted");
                }
                return ok;
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
            {
                SetError(_api.LastErrorCode, _api.LastError ?? ex.Message);
                return false;
            }
        }, ct);
    }

    /// <summary>
    /// Requests the extras panel (token, rights, usage sections) rendered below the card.
    /// </summary>
    /// <param name="position">Requested panel position.</param>
    /// <returns>Embedded panel specs for the requested position.</returns>
    public override IReadOnlyList<EmbeddedPanelSpec> GetEmbeddedPanelSpecs(EmbeddedPanelPosition position)
    {
        if (position != EmbeddedPanelPosition.AfterCard)
        {
            return Array.Empty<EmbeddedPanelSpec>();
        }

        var parms = new Dictionary<string, object?> { ["Provider"] = this };
        return new[]
        {
            new EmbeddedPanelSpec(typeof(McpAccessExtrasPanel), parms, EmbeddedPanelPosition.AfterCard, Visible: Access is not null || IsMcpDisabled)
        };
    }

    /// <summary>
    /// Builds the generic card record with editable master data fields and read-only state fields.
    /// </summary>
    /// <param name="a">Access detail or <c>null</c>.</param>
    /// <returns>The card record for the generic card renderer.</returns>
    private CardRecord BuildCardRecord(McpAccessDetailDto? a)
    {
        var L = ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>();
        var editable = a is not null && (McpAccessStatus)a.Status != McpAccessStatus.Revoked;

        var levelName = a is null
            ? string.Empty
            : Enum.IsDefined(typeof(McpAccessLevel), (int)a.Level)
                ? ((McpAccessLevel)a.Level).ToString()
                : a.Level.ToString();
        var approvalName = a is null
            ? string.Empty
            : Enum.IsDefined(typeof(McpApprovalMode), (int)a.ApprovalMode)
                ? ((McpApprovalMode)a.ApprovalMode).ToString()
                : a.ApprovalMode.ToString();

        var fields = new List<CardField>
        {
            new CardField("Mcp_Card_Name", CardFieldKind.Text, text: a?.Name ?? string.Empty, editable: editable),
            new CardField("Mcp_Card_Description", CardFieldKind.Text, text: a?.Description ?? string.Empty, editable: editable,
                hint: "Mcp_Card_Description_Hint"),
            new CardField("Mcp_Card_Level", CardFieldKind.Text, text: levelName, editable: editable,
                lookupType: "Enum:McpAccessLevel",
                hint: a is null ? null : McpAccessText.LevelDescriptionKeyPrefix + levelName),
            new CardField("Mcp_Card_ApprovalMode", CardFieldKind.Text, text: approvalName, editable: editable,
                lookupType: "Enum:McpApprovalMode",
                hint: "Mcp_Card_ApprovalMode_Hint"),
            new CardField("Mcp_Card_ExpiresUtc", CardFieldKind.Date, text: a?.ExpiresUtc?.ToString("yyyy-MM-dd"), editable: editable,
                hint: "Mcp_Card_ExpiresUtc_Hint"),
            new CardField("Mcp_Card_AllowedIpRanges", CardFieldKind.Text, text: a?.AllowedIpRanges ?? string.Empty, editable: editable,
                hint: "Mcp_Card_AllowedIpRanges_Hint"),
            new CardField("Mcp_Card_Status", CardFieldKind.Text,
                text: a is null ? string.Empty : McpAccessText.Status(L, a.Status, a.IsExpired), editable: false),
            new CardField("Mcp_Card_LastUsedUtc", CardFieldKind.Text,
                text: a?.LastUsedUtc?.ToString("u") ?? (L["Mcp_Value_NeverUsed"].Value ?? "-"), editable: false),
            new CardField("Mcp_Card_TokenIssuedUtc", CardFieldKind.Text,
                text: a?.TokenIssuedUtc.ToString("u") ?? "-", editable: false),
            new CardField("Mcp_Card_CreatedUtc", CardFieldKind.Text,
                text: a?.CreatedUtc.ToString("u") ?? "-", editable: false)
        };

        var record = new CardRecord(fields, a);
        return ApplyPendingValues(ApplyEnumTranslations(record));
    }

    /// <inheritdoc />
    protected override bool IsSymbolUploadAllowed() => false;

    /// <inheritdoc />
    protected override SymbolParentRef GetSymbolParent()
        => new(AttachmentEntityKind.None, Guid.Empty);

    /// <inheritdoc />
    protected override Task AssignNewSymbolAsync(Guid? attachmentId)
        => Task.CompletedTask;

    /// <summary>
    /// Provides ribbon registers: navigation (Back) and management actions
    /// (Save, Rotate token, Activate/Deactivate, Revoke).
    /// </summary>
    /// <param name="localizer">Localizer used to resolve labels.</param>
    /// <returns>Ribbon registers for the card.</returns>
    protected override IReadOnlyList<UiRibbonRegister>? GetRibbonRegisterDefinition(IStringLocalizer localizer)
    {
        var navigation = new List<UiRibbonAction>
        {
            new UiRibbonAction("Back", localizer["Ribbon_Back"].Value, "<svg><use href='icons/sprite.svg#back'/></svg>",
                // The KI register inside setup is the home of the access management.
                UiRibbonItemSize.Large, false, null, () => { RaiseUiActionRequested("Back", "card/setup"); return Task.CompletedTask; })
            { MobileShortcut = true }
        };

        var manage = new List<UiRibbonAction>
        {
            new UiRibbonAction("Save", localizer["Ribbon_Save"].Value, "<svg><use href='icons/sprite.svg#save'/></svg>",
                UiRibbonItemSize.Large, Access is null || IsSaving || !HasPendingChanges, null, async () => { await SaveAsync(); })
            { MobileShortcut = true },
            new UiRibbonAction("Reset", localizer["Ribbon_Reset"].Value, "<svg><use href='icons/sprite.svg#undo'/></svg>",
                UiRibbonItemSize.Small, Access is null || IsSaving || !HasPendingChanges, null, async () => { await ResetPendingAsync(); })
        };

        if (Access is not null)
        {
            var revoked = (McpAccessStatus)Access.Status == McpAccessStatus.Revoked;
            if (!revoked)
            {
                manage.Add(new UiRibbonAction("RotateToken", localizer["Mcp_Ribbon_RotateToken"].Value,
                    "<svg><use href='icons/sprite.svg#key'/></svg>",
                    UiRibbonItemSize.Small, IsSaving, null, async () => { await RotateTokenAsync(); }));

                if ((McpAccessStatus)Access.Status == McpAccessStatus.Active)
                {
                    manage.Add(new UiRibbonAction("Deactivate", localizer["Ribbon_Deactivate"].Value,
                        "<svg><use href='icons/sprite.svg#archive'/></svg>",
                        UiRibbonItemSize.Small, IsSaving, null, async () => { await DeactivateAsync(); }));
                }
                else
                {
                    manage.Add(new UiRibbonAction("Activate", localizer["Ribbon_Activate"].Value,
                        "<svg><use href='icons/sprite.svg#check'/></svg>",
                        UiRibbonItemSize.Small, IsSaving, null, async () => { await ActivateAsync(); }));
                }
            }

            manage.Add(new UiRibbonAction("Revoke", localizer["Mcp_Ribbon_Revoke"].Value,
                "<svg><use href='icons/sprite.svg#delete'/></svg>",
                UiRibbonItemSize.Small, revoked || IsSaving, null, async () => { await RevokeAsync(); }));
        }

        var tabs = new List<UiRibbonTab>
        {
            new UiRibbonTab(localizer["Ribbon_Group_Navigation"].Value, navigation, Sort: 0),
            new UiRibbonTab(localizer["Ribbon_Group_Manage"].Value, manage, Sort: 10)
        };

        return new List<UiRibbonRegister> { new UiRibbonRegister(UiRibbonRegisterKind.Actions, tabs) };
    }

    /// <summary>
    /// Discards every unsaved draft — the pending master-data edits as well as the matrix,
    /// filter and approval-grant drafts — and rebuilds the card from the loaded
    /// <see cref="McpAccessDetailDto"/>. Already persisted server state is never touched:
    /// the reset performs no write and no re-fetch.
    /// </summary>
    private Task ResetPendingAsync()
    {
        if (IsSaving) return Task.CompletedTask;
        _preserveDraftsOnNextLoad = false;
        ClearPendingChanges();
        Drafts.Reset();
        if (Access is not null)
        {
            CardRecord = BuildCardRecord(Access);
        }
        RaiseStateChanged();
        return Task.CompletedTask;
    }
}
