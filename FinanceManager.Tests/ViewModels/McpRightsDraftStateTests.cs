using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.ViewModels.Mcp;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers the draft/baseline mechanics of <see cref="McpRightsDraftState"/>: read implication,
/// dirty detection per area, filter merging into scope rows and the reset semantics.
/// </summary>
public sealed class McpRightsDraftStateTests
{
    private static McpAccessScopeDto Scope(McpDataType dt, McpRightKind r, Guid? id = null,
        string? accountTypes = null, string? contactCats = null)
        => new(id ?? Guid.Empty, (short)dt, (short)r, accountTypes, contactCats, null, null, null);

    private static McpAccessDetailDto Detail(Guid id,
        IReadOnlyList<McpAccessScopeDto>? scopes = null,
        IReadOnlyList<McpAccessApprovalGrantDto>? grants = null,
        McpAccessLevel level = McpAccessLevel.Individuell)
        => new(id, "test-access", null, (short)level, (short)McpApprovalMode.Granular,
            (short)McpAccessStatus.Active, null, false, null, null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, null,
            scopes ?? Array.Empty<McpAccessScopeDto>(),
            grants ?? Array.Empty<McpAccessApprovalGrantDto>(),
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null);

    /// <summary>Setting a non-Read right automatically adds Read on the same data type.</summary>
    [Fact]
    public void ToggleScopeCell_NonRead_AddsReadImplicitly()
    {
        var state = new McpRightsDraftState();
        state.Reseed(Detail(Guid.NewGuid()));

        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Modify);

        Assert.Contains((McpDataType.Contacts, McpRightKind.Modify), state.MatrixDraft);
        Assert.Contains((McpDataType.Contacts, McpRightKind.Read), state.MatrixDraft);
    }

    /// <summary>Removing Read cascades to every other right of the same data type.</summary>
    [Fact]
    public void ToggleScopeCell_RemoveRead_RemovesOtherRights()
    {
        var state = new McpRightsDraftState();
        state.Reseed(Detail(Guid.NewGuid()));

        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Modify);
        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        Assert.DoesNotContain((McpDataType.Contacts, McpRightKind.Read), state.MatrixDraft);
        Assert.DoesNotContain((McpDataType.Contacts, McpRightKind.Modify), state.MatrixDraft);
    }

    /// <summary>Matrix dirty detection covers changes and the return to the baseline.</summary>
    [Fact]
    public void IsMatrixDirty_DetectsChangesAgainstBaseline()
    {
        var id = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id, new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));

        Assert.False(state.IsMatrixDirty);

        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        Assert.True(state.IsMatrixDirty);

        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        Assert.False(state.IsMatrixDirty);
    }

    /// <summary>Filter dirty detection works per scope row and dimension.</summary>
    [Fact]
    public void IsFilterDirty_PerScopeAndDimension()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id, new[]
        {
            Scope(McpDataType.Postings, McpRightKind.Read, scopeId),
            Scope(McpDataType.Contacts, McpRightKind.Read, otherId)
        }));

        Assert.False(state.IsFiltersDirty);

        state.ToggleFilter(scopeId, "AccountTypes", "0");
        Assert.True(state.IsFilterDirty(scopeId));
        Assert.False(state.IsFilterDirty(otherId));
        Assert.True(state.IsFiltersDirty);
        Assert.Equal(new[] { scopeId }, state.GetDirtyFilterScopeIds());

        state.ToggleFilter(scopeId, "AccountTypes", "0");
        Assert.False(state.IsFilterDirty(scopeId));
        Assert.False(state.IsFiltersDirty);
    }

    /// <summary>Grant dirty detection compares the draft against the persisted baseline.</summary>
    [Fact]
    public void IsGrantsDirty_DetectsChanges()
    {
        var id = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id, grants: new[]
        {
            new McpAccessApprovalGrantDto(Guid.NewGuid(), (short)McpDataType.Contacts, (short)McpRightKind.Read)
        }));

        Assert.False(state.IsGrantsDirty);

        state.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        Assert.True(state.IsGrantsDirty);

        state.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        Assert.False(state.IsGrantsDirty);
    }

    /// <summary>
    /// Scope rows built from the matrix draft merge the filter drafts into the row CSVs;
    /// untouched rows keep their persisted CSVs, new tuples are added filter-less.
    /// </summary>
    [Fact]
    public void BuildScopeRows_MergesFilterDraftsIntoCsvs()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id, new[]
        {
            Scope(McpDataType.Postings, McpRightKind.Read, scopeId, accountTypes: "1")
        }));

        state.ToggleFilter(scopeId, "AccountTypes", "0");
        state.ToggleFilter(scopeId, "AccountTypes", "1"); // removes persisted "1"
        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read); // new tuple

        var rows = state.BuildScopeRows();

        var postings = rows.Single(r => r.DataType == (short)McpDataType.Postings);
        Assert.Equal("0", postings.AccountTypesCsv);
        var contacts = rows.Single(r => r.DataType == (short)McpDataType.Contacts);
        Assert.Null(contacts.AccountTypesCsv);
    }

    /// <summary>Reset restores the baseline in matrix, filter and grant drafts.</summary>
    [Fact]
    public void Reset_RestoresBaselineAllAreas()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) },
            new[] { new McpAccessApprovalGrantDto(Guid.NewGuid(), (short)McpDataType.Contacts, (short)McpRightKind.Read) }));

        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        state.ToggleFilter(scopeId, "AccountTypes", "0");
        state.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        Assert.True(state.IsMatrixDirty);
        Assert.True(state.IsFiltersDirty);
        Assert.True(state.IsGrantsDirty);

        state.Reset();

        Assert.False(state.IsMatrixDirty);
        Assert.False(state.IsFiltersDirty);
        Assert.False(state.IsGrantsDirty);
        Assert.Contains((McpDataType.Postings, McpRightKind.Read), state.MatrixDraft);
        Assert.Contains((McpDataType.Contacts, McpRightKind.Read), state.GrantDraft);
    }

    /// <summary>
    /// After a baseline update that preserves drafts, a successfully persisted area converges
    /// (draft matches the new baseline) while failed areas stay dirty.
    /// </summary>
    [Fact]
    public void UpdateBaselinePreservingDrafts_ConvergesPersistedAreas_KeepsFailedDirty()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id, new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));

        // User edits: filter on the persisted row + new matrix tuple.
        state.ToggleFilter(scopeId, "AccountTypes", "0");
        state.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        // Simulate: filter save succeeded server-side, matrix save did not (still no Contacts row).
        var reloaded = Detail(id, new[]
        {
            Scope(McpDataType.Postings, McpRightKind.Read, scopeId, accountTypes: "0")
        });
        state.UpdateBaselinePreservingDrafts(reloaded);

        Assert.False(state.IsFiltersDirty);
        Assert.True(state.IsMatrixDirty);
        Assert.Contains((McpDataType.Contacts, McpRightKind.Read), state.MatrixDraft);
    }

    /// <summary>
    /// Regression: derived standard-level scopes use Guid.Empty ids, but without an actual matrix
    /// addition they must not be mistaken for newly added tuples.
    /// </summary>
    [Fact]
    public void HasUnpersistedNewTuples_StandardLevelWithoutMatrixChange_IsFalse()
    {
        var state = new McpRightsDraftState();
        state.Reseed(Detail(Guid.NewGuid(),
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) },
            level: McpAccessLevel.Analyse));

        Assert.False(state.IsMatrixDirty);
        Assert.False(state.HasUnpersistedNewTuples);
    }

    /// <summary>
    /// Selective convergence after a persisted non-individual level replaces matrix and filter
    /// drafts with the new effective baseline while preserving the level-independent grant draft.
    /// </summary>
    [Fact]
    public void UpdateBaselinePreservingDrafts_ConvergeLevelDependentAreas_PreservesOnlyGrantDraft()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var state = new McpRightsDraftState();
        state.Reseed(Detail(id,
            new[] { Scope(McpDataType.Contacts, McpRightKind.Read, scopeId) },
            new[] { new McpAccessApprovalGrantDto(Guid.NewGuid(), (short)McpDataType.Contacts, (short)McpRightKind.Read) }));
        state.ToggleFilter(scopeId, "AccountTypes", "0");
        state.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);

        var standardProfile = Detail(id,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) },
            new[] { new McpAccessApprovalGrantDto(Guid.NewGuid(), (short)McpDataType.Contacts, (short)McpRightKind.Read) },
            level: McpAccessLevel.Analyse);
        state.UpdateBaselinePreservingDrafts(standardProfile, convergeLevelDependentDrafts: true);

        Assert.False(state.IsMatrixDirty);
        Assert.False(state.IsFiltersDirty);
        Assert.True(state.IsGrantsDirty);
        Assert.Equal(new[] { (McpDataType.Postings, McpRightKind.Read) }, state.MatrixDraft);
    }
}
