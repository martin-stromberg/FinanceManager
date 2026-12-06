using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Mcp;

namespace FinanceManager.Web.ViewModels.Mcp;

/// <summary>
/// Central draft state of the MCP access rights areas (scope matrix, per-row filters and
/// approval grants) owned by <see cref="McpAccessCardViewModel"/>. Holds the baseline
/// (last loaded/persisted server state) next to the local drafts; dirty flags are derived
/// by comparing draft and baseline. Nothing here persists — the view model orchestrates
/// the existing API endpoints.
/// </summary>
public sealed class McpRightsDraftState
{
    /// <summary>The five stable filter dimension names of a scope row.</summary>
    public static readonly IReadOnlyList<string> Dimensions = new[]
    {
        "AccountTypes", "ContactCategories", "SecurityCategories", "SavingsPlanCategories", "AttachmentCategories"
    };

    private Guid _accessId;
    private bool _initialized;

    private readonly HashSet<(McpDataType DataType, McpRightKind Right)> _matrixBaseline = new();
    private readonly HashSet<(McpDataType DataType, McpRightKind Right)> _matrixDraft = new();

    private readonly Dictionary<Guid, Dictionary<string, SortedSet<string>>> _filterBaseline = new();
    private readonly Dictionary<Guid, Dictionary<string, SortedSet<string>>> _filterDrafts = new();

    private IReadOnlyList<McpAccessScopeDto> _baselineRows = Array.Empty<McpAccessScopeDto>();

    private readonly HashSet<(McpDataType DataType, McpRightKind Right)> _grantBaseline = new();
    private readonly HashSet<(McpDataType DataType, McpRightKind Right)> _grantDraft = new();

    /// <summary>Current matrix draft cells (read-only view).</summary>
    public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> MatrixDraft => _matrixDraft;

    /// <summary>Current grant draft cells (read-only view).</summary>
    public IReadOnlySet<(McpDataType DataType, McpRightKind Right)> GrantDraft => _grantDraft;

    /// <summary>Whether the matrix draft differs from the persisted baseline.</summary>
    public bool IsMatrixDirty
    {
        get { return !_matrixDraft.SetEquals(_matrixBaseline); }
    }

    /// <summary>Whether the grant draft differs from the persisted baseline.</summary>
    public bool IsGrantsDirty
    {
        get { return !_grantDraft.SetEquals(_grantBaseline); }
    }

    /// <summary>Whether any persisted scope row has a dirty filter draft.</summary>
    public bool IsFiltersDirty
    {
        get { return _filterDrafts.Keys.Any(IsFilterDirty); }
    }

    /// <summary>
    /// Whether the matrix draft contains at least one tuple without a persisted scope row —
    /// filters for such tuples can only be edited after saving.
    /// </summary>
    public bool HasUnpersistedNewTuples
    {
        get
        {
            return _matrixDraft
                .Where(t => !_matrixBaseline.Contains(t))
                .Any(t => !_baselineRows.Any(r =>
                    r.Id != Guid.Empty && r.DataType == (short)t.DataType && r.Right == (short)t.Right));
        }
    }

    /// <summary>
    /// Fully reseeds baseline and drafts from the loaded detail — used on first load, after
    /// a completely successful save and after the individual-edit switch.
    /// </summary>
    /// <param name="detail">The loaded access detail.</param>
    public void Reseed(McpAccessDetailDto detail)
    {
        SeedBaseline(detail);
        CopyBaselineToDrafts();
    }

    /// <summary>
    /// Updates only the baseline from the loaded detail while keeping the current drafts —
    /// used after a partial save failure: areas already persisted converge naturally because
    /// the new baseline matches their drafts; failed or not-yet-executed areas stay dirty.
    /// Filter drafts of scope rows that no longer exist server-side are dropped. When the
    /// access was successfully persisted on a non-individual level, matrix and filter drafts
    /// are instead converged explicitly to the new effective baseline: those areas are
    /// level-dependent and can never be persisted against a standard level. Grant drafts are
    /// level-independent and are preserved in every case.
    /// </summary>
    /// <param name="detail">The loaded access detail.</param>
    /// <param name="convergeLevelDependentDrafts">Whether matrix and filter drafts must converge to the new baseline.</param>
    public void UpdateBaselinePreservingDrafts(McpAccessDetailDto detail, bool convergeLevelDependentDrafts = false)
    {
        if (!_initialized || _accessId != detail.Id)
        {
            Reseed(detail);
            return;
        }
        SeedBaseline(detail);
        if (convergeLevelDependentDrafts)
        {
            _matrixDraft.Clear();
            _matrixDraft.UnionWith(_matrixBaseline);
            _filterDrafts.Clear();
            foreach (var (scopeId, dims) in _filterBaseline)
            {
                _filterDrafts[scopeId] = CopyDimensions(dims);
            }
            return;
        }
        foreach (var scopeId in _filterDrafts.Keys.ToList())
        {
            if (!_filterBaseline.ContainsKey(scopeId))
            {
                _filterDrafts.Remove(scopeId);
            }
        }
    }

    private void SeedBaseline(McpAccessDetailDto detail)
    {
        _accessId = detail.Id;
        _initialized = true;
        _baselineRows = detail.EffectiveScopes;

        _matrixBaseline.Clear();
        foreach (var s in detail.EffectiveScopes)
        {
            _matrixBaseline.Add(((McpDataType)s.DataType, (McpRightKind)s.Right));
        }

        _filterBaseline.Clear();
        foreach (var s in detail.EffectiveScopes.Where(s => s.Id != Guid.Empty))
        {
            _filterBaseline[s.Id] = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal)
            {
                ["AccountTypes"] = ParseCsv(s.AccountTypesCsv),
                ["ContactCategories"] = ParseCsv(s.ContactCategoryIdsCsv),
                ["SecurityCategories"] = ParseCsv(s.SecurityCategoryIdsCsv),
                ["SavingsPlanCategories"] = ParseCsv(s.SavingsPlanCategoryIdsCsv),
                ["AttachmentCategories"] = ParseCsv(s.AttachmentCategoryIdsCsv)
            };
        }

        _grantBaseline.Clear();
        foreach (var g in detail.ApprovalGrants)
        {
            _grantBaseline.Add(((McpDataType)g.DataType, (McpRightKind)g.Right));
        }
    }

    private void CopyBaselineToDrafts()
    {
        _matrixDraft.Clear();
        _matrixDraft.UnionWith(_matrixBaseline);

        _grantDraft.Clear();
        _grantDraft.UnionWith(_grantBaseline);

        _filterDrafts.Clear();
        foreach (var (scopeId, dims) in _filterBaseline)
        {
            _filterDrafts[scopeId] = CopyDimensions(dims);
        }
    }

    private static Dictionary<string, SortedSet<string>> CopyDimensions(Dictionary<string, SortedSet<string>> dims)
    {
        var copy = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var (dim, values) in dims)
        {
            copy[dim] = new SortedSet<string>(values, StringComparer.Ordinal);
        }
        return copy;
    }

    /// <summary>
    /// Discards all drafts and restores the baseline in every area (matrix, filters, grants).
    /// </summary>
    public void Reset()
    {
        CopyBaselineToDrafts();
    }

    /// <summary>
    /// Toggles one matrix cell in the draft. Removing <see cref="McpRightKind.Read"/> cascades
    /// to every other right of the same data type; setting a non-Read right implies Read.
    /// </summary>
    /// <param name="dataType">The data type of the cell.</param>
    /// <param name="right">The right kind of the cell.</param>
    public void ToggleScopeCell(McpDataType dataType, McpRightKind right)
    {
        if (_matrixDraft.Remove((dataType, right)))
        {
            if (right == McpRightKind.Read)
            {
                _matrixDraft.RemoveWhere(k => k.DataType == dataType && k.Right != right);
            }
        }
        else
        {
            _matrixDraft.Add((dataType, right));
            if (right != McpRightKind.Read)
            {
                _matrixDraft.Add((dataType, McpRightKind.Read));
            }
        }
    }

    /// <summary>
    /// Toggles one value of one filter dimension of a persisted scope row.
    /// Rows without a draft entry (not persisted) are ignored.
    /// </summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <param name="dimension">Filter dimension name (one of <see cref="Dimensions"/>).</param>
    /// <param name="value">The value to toggle.</param>
    public void ToggleFilter(Guid scopeId, string dimension, string value)
    {
        if (!_filterDrafts.TryGetValue(scopeId, out var dims)) return;
        if (!dims.TryGetValue(dimension, out var set)) return;
        if (!set.Remove(value))
        {
            set.Add(value);
        }
    }

    /// <summary>
    /// Toggles one grant cell in the draft.
    /// </summary>
    /// <param name="dataType">The data type of the cell.</param>
    /// <param name="right">The right kind of the cell.</param>
    public void ToggleGrantCell(McpDataType dataType, McpRightKind right)
    {
        if (!_grantDraft.Remove((dataType, right)))
        {
            _grantDraft.Add((dataType, right));
        }
    }

    /// <summary>Whether the matrix draft still contains the tuple of the supplied scope row.</summary>
    /// <param name="dataType">Data type value of the row.</param>
    /// <param name="right">Right kind value of the row.</param>
    /// <returns><see langword="true"/> when the tuple remains in the matrix draft.</returns>
    public bool MatrixDraftContains(short dataType, short right)
        => _matrixDraft.Contains(((McpDataType)dataType, (McpRightKind)right));

    /// <summary>Returns the currently drafted values of one filter dimension of a scope row.</summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <param name="dimension">Filter dimension name.</param>
    /// <returns>The drafted values; an empty set when no draft exists.</returns>
    public IReadOnlySet<string> GetFilterValues(Guid scopeId, string dimension)
    {
        if (_filterDrafts.TryGetValue(scopeId, out var dims)
            && dims.TryGetValue(dimension, out var set))
        {
            return set;
        }
        return new SortedSet<string>(StringComparer.Ordinal);
    }

    /// <summary>Whether the filter draft of one persisted scope row differs from its baseline.</summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <returns><see langword="true"/> when any dimension differs.</returns>
    public bool IsFilterDirty(Guid scopeId)
    {
        if (!_filterDrafts.TryGetValue(scopeId, out var draftDims)
            || !_filterBaseline.TryGetValue(scopeId, out var baseDims))
        {
            return false;
        }
        foreach (var dim in Dimensions)
        {
            if (!draftDims[dim].SetEquals(baseDims[dim]))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Returns the ids of all persisted scope rows with a dirty filter draft in a
    /// deterministic order — by (DataType, Right, Id) of the baseline row.
    /// </summary>
    /// <returns>The dirty scope row ids.</returns>
    public IReadOnlyList<Guid> GetDirtyFilterScopeIds()
    {
        return _filterDrafts.Keys
            .Where(IsFilterDirty)
            .OrderBy(id => _baselineRows.FirstOrDefault(r => r.Id == id)?.DataType ?? short.MaxValue)
            .ThenBy(id => _baselineRows.FirstOrDefault(r => r.Id == id)?.Right ?? short.MaxValue)
            .ThenBy(id => id)
            .ToList();
    }

    /// <summary>Returns the baseline scope row of a persisted scope id, when present.</summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <returns>The baseline row or <c>null</c>.</returns>
    public McpAccessScopeDto? GetBaselineRow(Guid scopeId)
        => _baselineRows.FirstOrDefault(r => r.Id == scopeId);

    /// <summary>
    /// Builds the filter-set request of one persisted scope row from its draft.
    /// </summary>
    /// <param name="scopeId">Persisted scope row id.</param>
    /// <returns>The filter-set request covering all five dimensions.</returns>
    public McpFilterSetRequest BuildFilterRequest(Guid scopeId)
    {
        var dims = _filterDrafts[scopeId];
        return new McpFilterSetRequest(
            CsvOrNull(dims["AccountTypes"]),
            CsvOrNull(dims["ContactCategories"]),
            CsvOrNull(dims["SecurityCategories"]),
            CsvOrNull(dims["SavingsPlanCategories"]),
            CsvOrNull(dims["AttachmentCategories"]));
    }

    /// <summary>
    /// Builds the scope rows for a full profile replacement from the matrix draft.
    /// Rows of already persisted tuples carry their filter CSVs — the filter draft when
    /// present, otherwise the persisted CSVs verbatim — so a matrix save never silently
    /// widens or narrows filters. Tuples without a persisted row are added filter-less.
    /// </summary>
    /// <returns>The scope rows ordered by (DataType, Right).</returns>
    public IReadOnlyList<McpAccessScopeDto> BuildScopeRows()
    {
        var rows = new List<McpAccessScopeDto>();
        foreach (var (dt, r) in _matrixDraft
            .OrderBy(k => (short)k.DataType)
            .ThenBy(k => (short)k.Right))
        {
            var rowsForTuple = _baselineRows
                .Where(s => s.DataType == (short)dt && s.Right == (short)r)
                .ToList();
            if (rowsForTuple.Count == 0)
            {
                rows.Add(new McpAccessScopeDto(Guid.Empty, (short)dt, (short)r, null, null, null, null, null));
                continue;
            }
            foreach (var existing in rowsForTuple)
            {
                if (_filterDrafts.TryGetValue(existing.Id, out var dims))
                {
                    rows.Add(new McpAccessScopeDto(Guid.Empty, (short)dt, (short)r,
                        CsvOrNull(dims["AccountTypes"]),
                        CsvOrNull(dims["ContactCategories"]),
                        CsvOrNull(dims["SecurityCategories"]),
                        CsvOrNull(dims["SavingsPlanCategories"]),
                        CsvOrNull(dims["AttachmentCategories"])));
                }
                else
                {
                    rows.Add(new McpAccessScopeDto(Guid.Empty, (short)dt, (short)r,
                        existing.AccountTypesCsv, existing.ContactCategoryIdsCsv, existing.SecurityCategoryIdsCsv,
                        existing.SavingsPlanCategoryIdsCsv, existing.AttachmentCategoryIdsCsv));
                }
            }
        }
        return rows;
    }

    /// <summary>
    /// Builds the grant rows for a full grant-profile replacement from the grant draft.
    /// </summary>
    /// <returns>The grant rows ordered by (DataType, Right).</returns>
    public IReadOnlyList<McpAccessApprovalGrantDto> BuildGrantDtos()
    {
        return _grantDraft
            .OrderBy(k => (short)k.DataType)
            .ThenBy(k => (short)k.Right)
            .Select(k => new McpAccessApprovalGrantDto(Guid.Empty, (short)k.DataType, (short)k.Right))
            .ToList();
    }

    private static SortedSet<string> ParseCsv(string? csv)
        => new((csv ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.Ordinal);

    private static string? CsvOrNull(SortedSet<string> values)
        => values.Count == 0 ? null : string.Join(",", values);
}
