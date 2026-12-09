using Bunit;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the dumb-component wiring of <see cref="McpRightsEditor"/>: the per-area dirty badges,
/// the absence of section save/reset buttons (persistence is ribbon-only), filter editability
/// of persisted rows while the matrix draft is open, and the visible hint for filter editing
/// of newly added matrix tuples.
/// </summary>
public sealed class McpRightsEditorTests : Bunit.BunitContext
{
    private sealed class TestLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }

    /// <summary>Registers the pass-through localizer.</summary>
    public McpRightsEditorTests()
    {
        Services.AddSingleton(typeof(IStringLocalizer<>), typeof(TestLocalizer<>));
    }

    private static McpAccessOptionsDto Options()
    {
        var rights = Enum.GetValues<McpRightKind>().Select(r => (short)r).ToList();
        var dataTypes = new List<McpDataTypeOptionDto>
        {
            new((short)McpDataType.Postings, nameof(McpDataType.Postings),
                new List<short> { (short)McpRightKind.Read, (short)McpRightKind.Suggest }),
            new((short)McpDataType.Contacts, nameof(McpDataType.Contacts),
                new List<short> { (short)McpRightKind.Read, (short)McpRightKind.Suggest, (short)McpRightKind.Modify, (short)McpRightKind.Create })
        };
        return new McpAccessOptionsDto(
            dataTypes,
            rights,
            new List<string> { "AccountTypes", "ContactCategories", "SecurityCategories", "SavingsPlanCategories", "AttachmentCategories" },
            Array.Empty<McpCategoryOptionDto>(),
            Array.Empty<McpCategoryOptionDto>(),
            Array.Empty<McpCategoryOptionDto>(),
            Array.Empty<McpCategoryOptionDto>(),
            true);
    }

    private static McpAccessScopeDto Scope(McpDataType dt, McpRightKind r, Guid? id = null)
        => new(id ?? Guid.Empty, (short)dt, (short)r, null, null, null, null, null);

    private static McpAccessDetailDto Detail(Guid id, McpApprovalMode mode,
        IReadOnlyList<McpAccessScopeDto>? scopes = null,
        IReadOnlyList<McpAccessApprovalGrantDto>? grants = null,
        McpAccessLevel level = McpAccessLevel.Individuell)
        => new(id, "test-access", null, (short)level, (short)mode,
            (short)McpAccessStatus.Active, null, false, null, null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, null,
            scopes ?? Array.Empty<McpAccessScopeDto>(),
            grants ?? Array.Empty<McpAccessApprovalGrantDto>(),
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null);

    private static async Task<McpAccessCardViewModel> CreateLoadedProviderAsync(
        Guid id, McpAccessDetailDto detail)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(TestLocalizer<>));
        var api = new Mock<IApiClient>();
        api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(detail);
        api.Setup(x => x.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<McpAccessLevelDto>());
        api.Setup(x => x.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Options());
        services.AddSingleton(api.Object);
        services.AddSingleton(new Mock<IConfirmationService>().Object);
        var vm = new McpAccessCardViewModel(services.BuildServiceProvider(), api.Object);
        await vm.LoadAsync(id);
        return vm;
    }

    /// <summary>The editor renders no section save or reset buttons — persistence is ribbon-only.</summary>
    [Fact]
    public async Task Editor_HasNoSectionSaveOrResetButtons()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) },
            new[] { new McpAccessApprovalGrantDto(Guid.NewGuid(), (short)McpDataType.Contacts, (short)McpRightKind.Read) }));
        vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);

        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        Assert.DoesNotContain("Btn_Save", cut.Markup);
        Assert.DoesNotContain("Mcp_Matrix_Reset", cut.Markup);
        Assert.Empty(cut.FindAll("button.btn-primary"));
    }

    /// <summary>Each dirty area renders its own dirty badge inside the matching section.</summary>
    [Fact]
    public async Task Editor_ShowsDirtyBadgePerDirtyArea()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        Assert.Empty(cut.FindAll(".dirty-badge"));

        vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".dirty-badge[data-dirty-area='matrix']")));

        vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".dirty-badge[data-dirty-area='filters']")));

        vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".dirty-badge[data-dirty-area='grants']")));
    }

    /// <summary>
    /// Filter checkboxes of persisted rows stay editable while the matrix draft is open —
    /// the filters travel inside the scope rows when the matrix is saved.
    /// </summary>
    [Fact]
    public async Task Editor_FilterCheckboxes_EditableWithOpenMatrixDraft()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        Assert.True(vm.IsMatrixDirty);

        cut.WaitForAssertion(() =>
        {
            var checkbox = cut.Find("input[data-mcp-scope-id]");
            Assert.False(checkbox.HasAttribute("disabled"));
        });
    }

    /// <summary>
    /// A newly checked matrix tuple without a persisted scope row shows the localized hint that
    /// its filters can only be set after saving.
    /// </summary>
    [Fact]
    public async Task Editor_NewMatrixTuple_ShowsNewScopesFilterHint()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        Assert.DoesNotContain("Mcp_Filters_NewScopesAfterSave", cut.Markup);

        vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        cut.WaitForAssertion(() => Assert.Contains("Mcp_Filters_NewScopesAfterSave", cut.Markup));
    }

    /// <summary>Matrix cells bind the draft state and carry the stable data anchors.</summary>
    [Fact]
    public async Task Editor_MatrixCells_BindDraftStateWithDataAnchors()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        var postingsRead = cut.Find("input[data-mcp-datatype='Postings'][data-mcp-right='Read']");
        Assert.True(postingsRead.HasAttribute("checked"));

        var contactsRead = cut.Find("input[data-mcp-datatype='Contacts'][data-mcp-right='Read']");
        Assert.False(contactsRead.HasAttribute("checked"));

        contactsRead.Change(true);

        cut.WaitForAssertion(() =>
        {
            var updated = cut.Find("input[data-mcp-datatype='Contacts'][data-mcp-right='Read']");
            Assert.True(updated.HasAttribute("checked"));
        });
        Assert.True(vm.IsMatrixDirty);
    }

    /// <summary>A pending switch to Individuell immediately unlocks the matrix as part of the resulting draft.</summary>
    [Fact]
    public async Task Editor_PendingIndividualLevel_MakesMatrixEditable()
    {
        var id = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) }, level: McpAccessLevel.Analyse));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));
        var cell = cut.Find("input[data-mcp-datatype='Contacts'][data-mcp-right='Read']");
        Assert.True(cell.HasAttribute("disabled"));

        var levelField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Level");
        vm.ValidateFieldValue(levelField, nameof(McpAccessLevel.Individuell));

        cut.WaitForAssertion(() =>
        {
            var updated = cut.Find("input[data-mcp-datatype='Contacts'][data-mcp-right='Read']");
            Assert.False(updated.HasAttribute("disabled"));
        });
    }

    /// <summary>A pending switch to Granular immediately shows the grants area.</summary>
    [Fact]
    public async Task Editor_PendingGranularApprovalMode_ShowsGrantsArea()
    {
        var id = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));
        Assert.Empty(cut.FindAll(".mcp-grants-section"));

        var modeField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_ApprovalMode");
        vm.ValidateFieldValue(modeField, nameof(McpApprovalMode.Granular));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".mcp-grants-section")));
    }

    /// <summary>Filter rows whose matrix tuple was removed are disabled and explicitly marked.</summary>
    [Fact]
    public async Task Editor_FilterRowOfRemovedMatrixTuple_IsDisabledAndMarked()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        vm.ToggleScopeCell(McpDataType.Postings, McpRightKind.Read);

        cut.WaitForAssertion(() =>
        {
            var row = cut.Find("details[data-mcp-removed-row]");
            Assert.Equal("true", row.GetAttribute("data-mcp-removed-row"));
            Assert.Contains("Mcp_Filters_RemovedWithSave", row.InnerHtml);
            var checkbox = row.QuerySelector("input[data-mcp-scope-id]");
            Assert.NotNull(checkbox);
            Assert.True(checkbox!.HasAttribute("disabled"));
        });
    }

    /// <summary>
    /// Issue #672: the server-rendered markup carries no inline styles; layout and state
    /// are expressed through the semantic classes of app.McpRights.css.
    /// </summary>
    [Fact]
    public async Task Editor_RendersNoInlineStyles_UsesSemanticClasses()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        Assert.DoesNotContain("style=", cut.Markup);
        Assert.NotEmpty(cut.FindAll("table.fm-table.mcp-matrix-table"));
        Assert.NotEmpty(cut.FindAll(".mcp-filters-section .mcp-filter-row"));
    }

    /// <summary>A removed matrix tuple marks its filter row with the is-removed modifier class.</summary>
    [Fact]
    public async Task Editor_RemovedFilterRow_CarriesIsRemovedModifier()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        var row = cut.Find("details.mcp-filter-row");
        Assert.DoesNotContain("is-removed", row.ClassList);

        vm.ToggleScopeCell(McpDataType.Postings, McpRightKind.Read);

        cut.WaitForAssertion(() =>
        {
            var updated = cut.Find("details.mcp-filter-row");
            Assert.Contains("is-removed", updated.ClassList);
        });
    }

    /// <summary>Regression: unchanged derived standard-level scopes never trigger the new-tuple filter hint.</summary>
    [Fact]
    public async Task Editor_StandardLevelWithoutMatrixChange_ShowsNoNewTupleHint()
    {
        var id = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) }, level: McpAccessLevel.Analyse));

        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        Assert.DoesNotContain("Mcp_Filters_NewScopesAfterSave", cut.Markup);
    }

    /// <summary>
    /// Standard → pending Individuell → matrix edit → back to Standard leaves the matrix disabled,
    /// but explains the conflict instead of silently keeping an undismissable draft.
    /// </summary>
    [Fact]
    public async Task Editor_MatrixDraftWithNonIndividualResultingLevel_ShowsConflictHint()
    {
        var id = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) }, level: McpAccessLevel.Analyse));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));
        var levelField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Level");

        vm.ValidateFieldValue(levelField, nameof(McpAccessLevel.Individuell));
        vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        vm.ValidateFieldValue(levelField, nameof(McpAccessLevel.Analyse));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Mcp_Matrix_LevelConflictHint", cut.Markup);
            var cell = cut.Find("input[data-mcp-datatype='Contacts'][data-mcp-right='Read']");
            Assert.True(cell.HasAttribute("disabled"));
            Assert.True(cell.HasAttribute("checked"));
            Assert.NotEmpty(cut.FindAll(".dirty-badge[data-dirty-area='matrix']"));
        });
    }

    /// <summary>
    /// A dirty grant draft remains visible when the resulting mode leaves Granular; the section
    /// is disabled and carries an explanatory conflict hint instead of disappearing.
    /// </summary>
    [Fact]
    public async Task Editor_GrantDraftWithNonGranularResultingMode_StaysVisibleDisabledAndExplained()
    {
        var id = Guid.NewGuid();
        var vm = await CreateLoadedProviderAsync(id, Detail(id, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        var cut = Render<McpRightsEditor>(p => p.Add(x => x.Provider, vm));

        vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        var modeField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_ApprovalMode");
        vm.ValidateFieldValue(modeField, nameof(McpApprovalMode.PerAction));

        cut.WaitForAssertion(() =>
        {
            var section = cut.Find(".mcp-grants-section");
            Assert.Contains("Mcp_Grants_ModeConflictHint", section.InnerHtml);
            Assert.NotEmpty(section.QuerySelectorAll(".dirty-badge[data-dirty-area='grants']"));
            var cell = section.QuerySelector("input[data-mcp-grant-datatype='Contacts'][data-mcp-grant-right='Modify']");
            Assert.NotNull(cell);
            Assert.True(cell!.HasAttribute("disabled"));
            Assert.True(cell.HasAttribute("checked"));
        });
    }
}
