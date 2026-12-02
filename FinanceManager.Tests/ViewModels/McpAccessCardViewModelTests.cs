using FinanceManager.Domain.Mcp;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers the central pending model of <see cref="McpAccessCardViewModel"/>: aggregated dirty
/// state over card fields, scope matrix, filters and approval grants, the fixed confirmation
/// order, the sequential save orchestration with its partial-failure semantics and the
/// central reset. Also covers the master-data save confirmations against the RESULTING scope
/// profile (including the pending matrix draft) and the documented immediate special case
/// of <c>StartIndividualEditAsync</c>.
/// </summary>
public sealed class McpAccessCardViewModelTests
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    /// <summary>Test harness with a mutable server-side detail: the mock returns whatever
    /// <see cref="ServerDetail"/> currently holds, so tests can simulate the state after a
    /// (partially) successful persistence.</summary>
    private sealed class Harness
    {
        public McpAccessCardViewModel Vm { get; set; } = null!;
        public Mock<IApiClient> Api { get; set; } = null!;
        public Mock<IConfirmationService> Confirm { get; set; } = null!;
        public Guid Id { get; set; }
        public McpAccessDetailDto ServerDetail { get; set; } = null!;
        public List<string> CallOrder { get; } = new();
    }

    private static Harness CreateVm(Guid id, McpAccessDetailDto detail)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var api = new Mock<IApiClient>();
        var confirm = new Mock<IConfirmationService>();
        var harness = new Harness
        {
            Api = api,
            Confirm = confirm,
            Id = id,
            ServerDetail = detail
        };
        api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => harness.ServerDetail);
        api.Setup(x => x.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessLevelDto>());
        api.Setup(x => x.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAccessOptionsDto?)null);
        api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => harness.CallOrder.Add("update"));
        api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => harness.CallOrder.Add("scopes"));
        api.Setup(x => x.Mcp_SetFiltersAsync(id, It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => harness.CallOrder.Add("filters"));
        api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => harness.CallOrder.Add("grants"));
        confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        services.AddSingleton(confirm.Object);
        services.AddSingleton(api.Object);
        harness.Vm = new McpAccessCardViewModel(services.BuildServiceProvider(), api.Object);
        return harness;
    }

    private static McpAccessScopeDto Scope(McpDataType dataType, McpRightKind right, Guid? id = null)
        => new(id ?? Guid.Empty, (short)dataType, (short)right, null, null, null, null, null);

    private static McpAccessApprovalGrantDto Grant(McpDataType dataType, McpRightKind right)
        => new(Guid.NewGuid(), (short)dataType, (short)right);

    private static McpAccessDetailDto Detail(
        Guid id,
        McpAccessLevel level,
        McpApprovalMode mode,
        IReadOnlyList<McpAccessScopeDto>? scopes = null,
        IReadOnlyList<McpAccessApprovalGrantDto>? grants = null,
        string name = "test-access")
        => new(
            id,
            name,
            null,
            (short)level,
            (short)mode,
            (short)McpAccessStatus.Active,
            null,
            false,
            null,
            null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            null,
            null,
            scopes ?? Array.Empty<McpAccessScopeDto>(),
            grants ?? Array.Empty<McpAccessApprovalGrantDto>(),
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            null);

    private static void SetPending(McpAccessCardViewModel vm, string labelKey, string value)
        => vm.ValidateFieldValue(new CardField(labelKey, CardFieldKind.Text, text: value, editable: true), value);

    // ---------- Pending aggregation ----------

    /// <summary>The aggregated pending flag is raised by the matrix draft alone.</summary>
    [Fact]
    public async Task HasPendingChanges_TrueWhenOnlyMatrixDirty()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        Assert.False(h.Vm.HasPendingChanges);

        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        Assert.True(h.Vm.HasPendingChanges);
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.IsCardDirty);
    }

    /// <summary>The aggregated pending flag is raised by a filter draft alone.</summary>
    [Fact]
    public async Task HasPendingChanges_TrueWhenOnlyFilterDirty()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");

        Assert.True(h.Vm.HasPendingChanges);
        Assert.True(h.Vm.IsFiltersDirty);
        Assert.False(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.IsCardDirty);
    }

    /// <summary>The aggregated pending flag is raised by the grant draft alone.</summary>
    [Fact]
    public async Task HasPendingChanges_TrueWhenOnlyGrantsDirty()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);

        Assert.True(h.Vm.HasPendingChanges);
        Assert.True(h.Vm.IsGrantsDirty);
        Assert.False(h.Vm.IsCardDirty);
    }

    /// <summary>The aggregated pending flag is raised by a card-field pending alone.</summary>
    [Fact]
    public async Task HasPendingChanges_TrueWhenOnlyCardDirty()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");

        Assert.True(h.Vm.HasPendingChanges);
        Assert.True(h.Vm.IsCardDirty);
        Assert.False(h.Vm.IsMatrixDirty);
    }

    // ---------- Save orchestration ----------

    /// <summary>
    /// A save with every area dirty persists in the fixed order update → scopes → grants;
    /// because the matrix is dirty the filters travel inside the scope rows and the separate
    /// filter endpoint is not called.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SavesAllDirtyAreas_InOrder()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        // The matrix itself is unchanged (only filter/grant/card dirty): scopes are not written.
        Assert.Equal(new[] { "update", "filters", "grants" }, h.CallOrder);
    }

    /// <summary>
    /// When the matrix is dirty the filter drafts are merged into the scope-row CSVs and no
    /// separate filter call happens — the scope replacement already carries them.
    /// </summary>
    [Fact]
    public async Task SaveAsync_MatrixDirty_TransportsFiltersInScopeRows_NoSetFiltersCall()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read); // matrix expansion

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(id,
            It.Is<McpScopeSetRequest>(r =>
                r.Scopes.Single(s => s.DataType == (short)McpDataType.Postings).AccountTypesCsv == "0"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// With a clean matrix only the dirty rows are persisted through the filter endpoint in a
    /// deterministic order — sorted by (DataType, Right, Id).
    /// </summary>
    [Fact]
    public async Task SaveAsync_FiltersOnly_CallsSetFiltersPerDirtyScope()
    {
        var id = Guid.NewGuid();
        var scopePostings = Guid.NewGuid();
        var scopeContacts = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Postings, McpRightKind.Read, scopePostings),
                Scope(McpDataType.Contacts, McpRightKind.Read, scopeContacts)
            }));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleScopeFilter(scopeContacts, "AccountTypes", "0");
        h.Vm.ToggleScopeFilter(scopePostings, "AccountTypes", "1");

        var filterOrder = new List<Guid>();
        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback<Guid, Guid, McpFilterSetRequest, CancellationToken>((_, sid, _, _) => filterOrder.Add(sid));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        // Both dirty rows are written exactly once; after the successful save the reloaded
        // baseline converges the drafts.
        Assert.Equal(new[] { scopePostings, scopeContacts }, filterOrder);
        Assert.Empty(h.Vm.Drafts.GetDirtyFilterScopeIds());
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(id, scopeContacts, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(id, scopePostings, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Row-wise partial failure inside the filter step: the first dirty row counts as
    /// persisted (the converged baseline matches its draft), the failed row and rows not yet
    /// called stay dirty; the message names the failed row.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PartialFailureAtSecondFilterRow_CommitsFirstRowAndKeepsRemainingRowsDirty()
    {
        var id = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Accounts, McpRightKind.Read, first),
                Scope(McpDataType.Contacts, McpRightKind.Read, second)
            });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleScopeFilter(first, "AccountTypes", "0");
        h.Vm.ToggleScopeFilter(second, "AccountTypes", "1");

        // First row succeeds, second row fails.
        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, first, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, second, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // The server after the partial success: the first row carries the new filter.
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                new McpAccessScopeDto(first, (short)McpDataType.Accounts, (short)McpRightKind.Read, "0", null, null, null, null),
                Scope(McpDataType.Contacts, McpRightKind.Read, second)
            });

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.False(h.Vm.Drafts.IsFilterDirty(first));
        Assert.True(h.Vm.Drafts.IsFilterDirty(second));
        Assert.True(h.Vm.HasPendingChanges);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(h.Vm.LastError));
    }

    /// <summary>
    /// Compatible card-level confirmations run in their fixed order: downgrade before the
    /// pre-approved critical confirmation. Grant and matrix confirmations are intentionally not
    /// combined here because dirty drafts of those level/mode-dependent areas are rejected when
    /// the resulting level or mode no longer supports them.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Confirmations_InFixedOrder()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        var titles = new List<string>();
        h.Confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback<ConfirmationRequest, CancellationToken>((r, _) => titles.Add(r.TitleResourceKey));

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter)); // downgrade from Individuell, matrix stays clean
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        Assert.Equal(new[]
        {
            "Confirmation_McpLevelDowngrade_Title",
            "Confirmation_McpPreApproved_Title"
        }, titles);
    }

    /// <summary>
    /// Cancelling any single confirmation aborts the whole save before the first API call —
    /// regardless of which dialog of the fixed order is rejected.
    /// </summary>
    /// <param name="cancelledTitle">Resource title of the confirmation dialog rejected in this case.</param>
    [Theory]
    [InlineData("Confirmation_McpLevelDowngrade_Title")]
    [InlineData("Confirmation_McpGrantWrite_Title")]
    [InlineData("Confirmation_McpPreApproved_Title")]
    public async Task SaveAsync_ConfirmationCancelled_PersistsNothing(string cancelledTitle)
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        h.Confirm.Setup(x => x.ConfirmAsync(
                It.Is<ConfirmationRequest>(r => r.TitleResourceKey == cancelledTitle), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        switch (cancelledTitle)
        {
            case "Confirmation_McpLevelDowngrade_Title":
                SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter));
                break;
            case "Confirmation_McpGrantWrite_Title":
                h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
                break;
            case "Confirmation_McpPreApproved_Title":
                SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
                h.Vm.ToggleScopeCell(McpDataType.StatementDrafts, McpRightKind.Book);
                break;
        }

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The pre-approved critical confirmation is triggered by Book/Delete tuples of the pending
    /// matrix draft even when the persisted profile does not contain them.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PreApprovedCheck_UsesPendingMatrixDraft()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        h.Vm.ToggleScopeCell(McpDataType.StatementDrafts, McpRightKind.Book);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(
            It.Is<ConfirmationRequest>(r =>
                r.Severity == ConfirmationSeverity.Critical
                && r.TitleResourceKey == "Confirmation_McpPreApproved_Title"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Partial failure at the scope step: the update already persisted (card draft dropped),
    /// matrix/filter/grant drafts survive dirty, the partial-failure message is shown and the
    /// card reloads.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PartialFailureAtScopes_KeepsFilterAndGrantDraftsDirty()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) },
            new[] { Grant(McpDataType.Contacts, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read); // matrix dirty
        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);

        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        // Server after the partial success: the description update is persisted.
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) },
            new[] { Grant(McpDataType.Contacts, McpRightKind.Read) });

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.False(h.Vm.IsCardDirty);
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.True(h.Vm.IsFiltersDirty);
        Assert.True(h.Vm.IsGrantsDirty);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        // The card was reloaded after the partial failure.
        h.Api.Verify(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    /// <summary>
    /// Regression with an individual starting profile that differs from the standard profile:
    /// when the level update succeeds but the later grant step fails, matrix/filter state converges
    /// to the new standard-profile baseline instead of becoming an unresolvable dirty loop, while
    /// the failed grant draft is preserved.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PartialGrantFailureAfterDowngrade_ConvergesMatrixAndFilters_KeepsGrantDirty()
    {
        var id = Guid.NewGuid();
        var customScopeId = Guid.NewGuid();
        var individualDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Contacts, McpRightKind.Read, customScopeId) });
        var h = CreateVm(id, individualDetail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Analyse));
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, McpAccessUpdateRequest, CancellationToken>((_, _, _) =>
            {
                h.CallOrder.Add("update");
                h.ServerDetail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.Granular,
                    new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) });
            })
            .ReturnsAsync(true);
        h.Api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.IsFiltersDirty);
        Assert.True(h.Vm.IsGrantsDirty);
        Assert.Contains((McpDataType.Postings, McpRightKind.Read), h.Vm.Drafts.MatrixDraft);
        Assert.DoesNotContain((McpDataType.Contacts, McpRightKind.Read), h.Vm.Drafts.MatrixDraft);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);

        h.CallOrder.Clear();
        h.Api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => h.CallOrder.Add("grants"));

        Assert.True(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.Equal(new[] { "grants" }, h.CallOrder);
    }

    /// <summary>
    /// A failure at the very first step is no partial success: nothing persisted, every draft
    /// stays dirty and the normal error display applies (no partial-failure code).
    /// </summary>
    [Fact]
    public async Task SaveAsync_FailureAtFirstStep_KeepsEverythingDirty()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.True(h.Vm.IsCardDirty);
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Retrying the save after a partial failure runs only the still-dirty areas and ends in a
    /// clean state — every endpoint replaces its area completely, so the retry is idempotent.
    /// </summary>
    [Fact]
    public async Task SaveAsync_RetryAfterPartialFailure_IsIdempotent()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        // First attempt: update succeeds, scopes fail.
        var scopesOk = false;
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => scopesOk)
            .Callback(() => h.CallOrder.Add("scopes"));
        h.ServerDetail = detail; // unchanged server state (only description persisted)

        var first = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);
        Assert.False(first);
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.IsCardDirty);
        h.CallOrder.Clear();

        // Retry: scopes now succeed — the server reflects the persisted profile afterwards.
        scopesOk = true;
        var newScopeId = Guid.NewGuid();
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()),
                Scope(McpDataType.Contacts, McpRightKind.Read, newScopeId)
            });

        var second = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(second);
        // No update call this time — the card fields were already persisted.
        Assert.DoesNotContain("update", h.CallOrder);
        Assert.Contains("scopes", h.CallOrder);
        Assert.False(h.Vm.HasPendingChanges);
    }

    /// <summary>Without any pending change the save performs no API call at all.</summary>
    [Fact]
    public async Task SaveAsync_NoPendingChanges_DoesNothing()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.CallOrder.Clear();

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }


    /// <summary>
    /// A save with all four areas dirty uses the complete productive orchestration order:
    /// update → scope replacement (including the filter transport) → grants. The separate filter
    /// endpoint is intentionally not called because its values already travel in the scope rows.
    /// </summary>
    [Fact]
    public async Task SaveAsync_AllFourDirtyAreas_UsesCompleteOrchestrationOrder()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        Assert.Equal(new[] { "update", "scopes", "grants" }, h.CallOrder);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(id,
            It.Is<McpScopeSetRequest>(r =>
                r.Scopes.Any(s => s.DataType == (short)McpDataType.Contacts && s.Right == (short)McpRightKind.Read)
                && r.Scopes.Single(s => s.DataType == (short)McpDataType.Postings).AccountTypesCsv == "0"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// The unresolvable combination of a level change away from Individuell and open matrix or
    /// filter drafts is rejected before the first confirmation and before the first API call.
    /// </summary>
    [Fact]
    public async Task SaveAsync_LevelAwayFromIndividualWithMatrixDraft_RejectedBeforePersisting()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Analyse));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_ConflictingDrafts", h.Vm.LastErrorCode);
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(h.Vm.IsMatrixDirty);
    }

    /// <summary>
    /// Regression: Standard → pending Individuell → matrix edit → back to Standard is rejected
    /// before the first API call as soon as the resulting level is no longer Individuell.
    /// </summary>
    [Fact]
    public async Task SaveAsync_StandardPendingIndividualMatrixThenBackToStandard_RejectedBeforePersisting()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.Empty) }));
        await h.Vm.LoadAsync(id);
        var levelField = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Level");

        h.Vm.ValidateFieldValue(levelField, nameof(McpAccessLevel.Individuell));
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Vm.ValidateFieldValue(levelField, nameof(McpAccessLevel.Analyse));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_ConflictingDrafts", h.Vm.LastErrorCode);
        Assert.True(h.Vm.IsMatrixDirty);
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// A dirty grant draft combined with a resulting non-granular approval mode is rejected
    /// before confirmations and before the first API call.
    /// </summary>
    [Fact]
    public async Task SaveAsync_NonGranularResultingModeWithGrantDraft_RejectedBeforePersisting()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PerAction));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_ConflictingDrafts", h.Vm.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(h.Vm.LastError));
        Assert.True(h.Vm.IsGrantsDirty);
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Returning a card field to its loaded baseline removes the pending dirty state.</summary>
    [Fact]
    public async Task ValidateFieldValue_ReturnToBaseline_RemovesPendingEntry()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction));
        await h.Vm.LoadAsync(id);
        var field = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Description");

        h.Vm.ValidateFieldValue(field, "changed");
        Assert.True(h.Vm.IsCardDirty);

        h.Vm.ValidateFieldValue(field, string.Empty);

        Assert.False(h.Vm.IsCardDirty);
        Assert.False(h.Vm.HasPendingChanges);
    }

    /// <summary>A reentrant save call is rejected while the first save operation is in flight.</summary>
    [Fact]
    public async Task SaveAsync_ReentrantCall_IsRejectedWhileSaving()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction));
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "new description");

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Returns(gate.Task);

        var first = h.Vm.SaveAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 50 && !h.Vm.IsSaving; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        Assert.True(h.Vm.IsSaving);

        var second = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(second);
        gate.SetResult(true);
        Assert.True(await first);
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// Persistence uses the immutable snapshot while inputs are busy-locked: an input attempted
    /// after the snapshot neither enters the in-flight update request nor creates a new pending value.
    /// </summary>
    [Fact]
    public async Task SaveAsync_UsesSnapshot_AndBlocksInputWhileSaving()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction));
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "snapshot-value");

        McpAccessUpdateRequest? captured = null;
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, McpAccessUpdateRequest, CancellationToken>((_, request, _) =>
            {
                captured = request;
                SetPending(h.Vm, "Mcp_Card_Description", "blocked-edit");
            })
            .ReturnsAsync(true);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        Assert.NotNull(captured);
        Assert.Equal("snapshot-value", captured!.Description);
        Assert.False(h.Vm.IsCardDirty);
        Assert.DoesNotContain("Mcp_Card_Description", h.Vm.PendingFieldValues.Keys);
    }

    /// <summary>
    /// Regression: reloads refresh baselines from authoritative server state even while another
    /// pending value exists. Returning the field to the actual server value afterwards is clean,
    /// not phantom-dirty against the pre-reload baseline.
    /// </summary>
    [Fact]
    public async Task ValidateFieldValue_ReturnToReloadedServerValue_RemovesPendingEntry()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction, name: "test-access");
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "local-draft");
        Assert.True(h.Vm.IsCardDirty);

        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction, name: "test-access") with
        {
            Description = "server-current"
        };
        await h.Vm.LoadAsync(id);
        Assert.True(h.Vm.IsCardDirty);
        var field = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Description");

        h.Vm.ValidateFieldValue(field, "server-current");

        Assert.False(h.Vm.IsCardDirty);
    }

    /// <summary>
    /// Regression for the defensive snapshot removal: a changed in-flight value survives the
    /// successful save, the reload captures the persisted server baseline, and returning to that
    /// server value afterwards removes the pending entry. The direct dictionary write simulates
    /// a persistence-time race behind the public input lock.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SnapshotRemovalAndReloadedBaseline_ReturnToServerValueIsClean()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction));
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "snapshot-value");

        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, McpAccessUpdateRequest, CancellationToken>((_, request, _) =>
            {
                h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction) with
                {
                    Description = request.Description
                };
                ((IDictionary<string, object?>)h.Vm.PendingFieldValues)["Mcp_Card_Description"] = "in-flight-edit";
            })
            .ReturnsAsync(true);

        Assert.True(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.True(h.Vm.IsCardDirty);
        Assert.Equal("in-flight-edit", h.Vm.PendingFieldValues["Mcp_Card_Description"]);

        var field = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Description");
        h.Vm.ValidateFieldValue(field, "snapshot-value");

        Assert.False(h.Vm.IsCardDirty);
    }

    /// <summary>
    /// Token rotation and activation-state changes do not alter the rights baseline, so open
    /// matrix and grant drafts survive their reloads instead of being silently discarded.
    /// </summary>
    [Fact]
    public async Task RotateAndStatusActions_PreserveRightsDraftsAcrossReload()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_RotateTokenAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new McpAccessRotatedDto(id, "plain-token", DateTime.UtcNow));
        h.Api.Setup(x => x.Mcp_ActivateAccessAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.True(await h.Vm.RotateTokenAsync(TestContext.Current.CancellationToken));
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.True(h.Vm.IsGrantsDirty);

        Assert.True(await h.Vm.ActivateAsync(TestContext.Current.CancellationToken));
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.True(h.Vm.IsGrantsDirty);
    }

    /// <summary>
    /// A stale preserve flag must never survive reset/reload-error paths: after a failed partial
    /// reload and an explicit reset, a later successful reload reseeds cleanly instead of
    /// reconstructing phantom drafts against the old baseline.
    /// </summary>
    [Fact]
    public async Task PartialReloadFailureResetThenLaterLoad_DoesNotCreatePhantomDrafts()
    {
        var id = Guid.NewGuid();
        var original = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) });
        var externallyChanged = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()),
                Scope(McpDataType.Contacts, McpRightKind.Read, Guid.NewGuid())
            });
        var h = CreateVm(id, original);
        var getCount = 0;
        h.Api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                getCount++;
                if (getCount == 2)
                {
                    throw new InvalidOperationException("reload failed");
                }
                return Task.FromResult<McpAccessDetailDto?>(getCount >= 3 ? externallyChanged : original);
            });
        await h.Vm.LoadAsync(id);
        // The pending card edit makes the update step succeed first, so the scope failure is a
        // genuine partial failure that triggers the partial reload this test exercises.
        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Assert.False(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.True(h.Vm.IsMatrixDirty);

        await FindAction(h.Vm, "Reset").Callback!();
        Assert.False(h.Vm.HasPendingChanges);

        await h.Vm.LoadAsync(id);

        Assert.False(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.HasPendingChanges);
        Assert.Contains((McpDataType.Contacts, McpRightKind.Read), h.Vm.Drafts.MatrixDraft);
    }

    /// <summary>
    /// Scope expansion precedes the grant confirmation when both compatible drafts are saved
    /// while the resulting mode remains Granular.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ScopeExpansionConfirmation_PrecedesGrantConfirmation()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        var titles = new List<string>();
        h.Confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback<ConfirmationRequest, CancellationToken>((r, _) => titles.Add(r.TitleResourceKey));

        h.Vm.ToggleScopeCell(McpDataType.StatementDrafts, McpRightKind.Book);
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);

        Assert.True(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.Equal(new[]
        {
            "Confirmation_McpScopeExpand_Title",
            "Confirmation_McpGrantWrite_Title"
        }, titles);
    }

    /// <summary>Cancelling the scope-expansion confirmation aborts before every API call.</summary>
    [Fact]
    public async Task SaveAsync_ScopeExpansionCancelled_PersistsNothing()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Confirm.Setup(x => x.ConfirmAsync(
                It.Is<ConfirmationRequest>(r => r.TitleResourceKey == "Confirmation_McpScopeExpand_Title"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        Assert.False(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- Reset ----------

    /// <summary>
    /// The central reset discards the drafts of every area — card fields, matrix, filters and
    /// grants — without a single write or re-fetch: the card is rebuilt from the loaded detail.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsAllAreaDrafts_WithoutApiCalls()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) },
            new[] { Grant(McpDataType.Contacts, McpRightKind.Read) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Vm.ToggleScopeFilter(scopeId, "AccountTypes", "0");
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        Assert.True(h.Vm.HasPendingChanges);

        await FindAction(h.Vm, "Reset").Callback!();

        Assert.False(h.Vm.HasPendingChanges);
        Assert.False(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.IsFiltersDirty);
        Assert.False(h.Vm.IsGrantsDirty);
        Assert.False(h.Vm.IsCardDirty);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        // no re-fetch either
        h.Api.Verify(x => x.Mcp_GetAccessAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>The enabled state of Save and Reset mirrors the aggregated pending state.</summary>
    [Fact]
    public async Task Ribbon_SaveAndReset_DisabledUnlessPending()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        Assert.True(FindAction(h.Vm, "Save").Disabled);
        Assert.True(FindAction(h.Vm, "Reset").Disabled);

        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        Assert.False(FindAction(h.Vm, "Save").Disabled);
        Assert.False(FindAction(h.Vm, "Reset").Disabled);
    }

    // ---------- StartIndividualEditAsync ----------

    /// <summary>
    /// The documented special case keeps the card-field carryover into the immediate update.
    /// An open grant draft is not persisted by the special case, but it is preserved across the
    /// reload because the level switch does not change the grant baseline.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_KeepsCardFieldCarryover_PreservesGrantDraft()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) },
            new[] { Grant(McpDataType.Contacts, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "carried-over");
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Modify);
        Assert.True(h.Vm.IsGrantsDirty);

        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(id,
            It.Is<McpAccessUpdateRequest>(r =>
                r.Level == (short)McpAccessLevel.Individuell
                && r.Description == "carried-over"),
            It.IsAny<CancellationToken>()), Times.Once);
        // the grant draft was not persisted by the special case, but it survives the reload
        h.Api.Verify(x => x.Mcp_SetApprovalGrantsAsync(It.IsAny<Guid>(), It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(h.Vm.IsGrantsDirty);
        Assert.True(h.Vm.HasPendingChanges);
    }

    /// <summary>
    /// The individual-edit multi-step operation uses the same busy lock as central saving:
    /// reentrant saves, immediate actions and card/rights inputs are blocked while it is in flight.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_BusyLock_BlocksSaveActionsAndInputs()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "carried-over");

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Returns(gate.Task);

        var operation = h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 50 && !h.Vm.IsSaving; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        Assert.True(h.Vm.IsSaving);

        Assert.False(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.RotateTokenAsync(TestContext.Current.CancellationToken));
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        var field = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Description");
        h.Vm.ValidateFieldValue(field, "blocked-edit");
        Assert.Equal("carried-over", h.Vm.PendingFieldValues["Mcp_Card_Description"]);
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        Assert.Empty(h.Vm.Drafts.GrantDraft);

        gate.SetResult(true);

        Assert.True(await operation);
        Assert.False(h.Vm.IsSaving);
        Assert.DoesNotContain("Mcp_Card_Description", h.Vm.PendingFieldValues.Keys);
    }

    /// <summary>
    /// Selective pending removal keeps a pending level that was not transmitted because the
    /// special case forces Individuell, while transmitted card fields are removed after success.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_NonTransmittedPendingLevel_IsKeptAfterSuccess()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter));
        SetPending(h.Vm, "Mcp_Card_Description", "carried-over");

        Assert.True(await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken));

        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(id,
            It.Is<McpAccessUpdateRequest>(r =>
                r.Level == (short)McpAccessLevel.Individuell
                && r.Description == "carried-over"),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(nameof(McpAccessLevel.Buchhalter), h.Vm.PendingFieldValues["Mcp_Card_Level"]);
        Assert.DoesNotContain("Mcp_Card_Description", h.Vm.PendingFieldValues.Keys);
        Assert.True(h.Vm.IsCardDirty);
    }

    // ---------- Previously existing coverage (kept) ----------

    /// <summary>
    /// Verifies that a combined save — level upgrade Analyse → Buchhalter plus approval mode
    /// → PreApproved in the same request — triggers the critical pre-approval confirmation even
    /// though the LOADED profile (read-only analysis scopes) contains no Book/Delete tuples:
    /// the check must evaluate the resulting Buchhalter profile.
    /// </summary>
    [Fact]
    public async Task SaveAsync_LevelUpgradeWithPreApproved_RequestsCriticalConfirmation()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter));
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(
            It.Is<ConfirmationRequest>(r =>
                r.Severity == ConfirmationSeverity.Critical
                && r.TitleResourceKey == "Confirmation_McpPreApproved_Title"),
            It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(id,
            It.Is<McpAccessUpdateRequest>(r =>
                r.Level == (short)McpAccessLevel.Buchhalter
                && r.ApprovalMode == (short)McpApprovalMode.PreApproved),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that switching the approval mode to PreApproved WITHOUT write rights in the
    /// resulting profile (level stays Analyse — read only) persists without any confirmation.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PreApprovedWithoutWriteRights_NoConfirmation()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Confirm.Invocations.Clear();

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifies that cancelling the critical confirmation aborts the combined save — the
    /// master-data update must not reach the API.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PreApprovedConfirmationCancelled_SkipsUpdate()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter));
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Verifies that a level change from a standard level to <see cref="McpAccessLevel.Individuell"/>
    /// seeds the persisted scope profile with the previously effective tuples — the matrix editor
    /// must start from the chosen level's rights, not from an empty set.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SwitchToIndividual_SeedsEffectiveScopes()
    {
        var id = Guid.NewGuid();
        var effective = new[]
        {
            Scope(McpDataType.Postings, McpRightKind.Read),
            Scope(McpDataType.Contacts, McpRightKind.Suggest)
        };
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.PerAction, effective);
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Individuell));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(id,
            It.Is<McpScopeSetRequest>(r =>
                r.Scopes.Count == 2
                && r.Scopes.Any(s => s.DataType == (short)McpDataType.Postings && s.Right == (short)McpRightKind.Read)
                && r.Scopes.Any(s => s.DataType == (short)McpDataType.Contacts && s.Right == (short)McpRightKind.Suggest)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that saving any other level (or an already-individual access) does not trigger
    /// the seeding call — the profile stays server-owned.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SwitchToStandardLevel_DoesNotSeed()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Buchhalter));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Verifies that switching to <see cref="McpAccessLevel.Individuell"/> plus PreApproved in
    /// the same save triggers the critical confirmation when the seeded (currently effective)
    /// profile grants booking — the resulting profile check must cover the switch case.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SwitchToIndividualWithPreApproved_RequestsCriticalConfirmation()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Buchhalter, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.StatementDrafts, McpRightKind.Book) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Individuell));
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(
            It.Is<ConfirmationRequest>(r =>
                r.Severity == ConfirmationSeverity.Critical
                && r.TitleResourceKey == "Confirmation_McpPreApproved_Title"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static UiRibbonAction FindAction(McpAccessCardViewModel vm, string actionId)
        => vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items)
            .Single(a => a.Id == actionId);

    /// <summary>
    /// The "Zurücksetzen" action must sit in the manage group directly behind Save as a small
    /// item with the undo icon and no mobile shortcut; it is disabled while there are no
    /// pending changes (or no access is loaded).
    /// </summary>
    [Fact]
    public async Task Ribbon_ContainsReset_AfterSave_InManageGroup()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction);
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        var manage = h.Vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .Single(t => t.Title == "Ribbon_Group_Manage");
        var saveIndex = manage.Items.ToList().FindIndex(i => i.Id == "Save");
        Assert.True(saveIndex >= 0);
        Assert.Equal(saveIndex + 1, manage.Items.ToList().FindIndex(i => i.Id == "Reset"));

        var reset = manage.Items[saveIndex + 1];
        Assert.Equal(UiRibbonItemSize.Small, reset.Size);
        Assert.Contains("#undo", reset.IconSvg);
        Assert.Equal("Ribbon_Reset", reset.Label);
        Assert.False(reset.MobileShortcut);
        Assert.True(reset.Disabled);
    }

    /// <summary>
    /// Reset discards pending master-data edits and rebuilds the card record from the loaded
    /// access detail without another fetch.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsPendingChanges()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction);
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        var nameField = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Name");
        h.Vm.ValidateFieldValue(nameField, "renamed-access");
        Assert.True(h.Vm.HasPendingChanges);

        var reset = FindAction(h.Vm, "Reset");
        Assert.False(reset.Disabled);
        await reset.Callback!();

        Assert.False(h.Vm.HasPendingChanges);
        Assert.Equal("test-access", h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Name").Text);
        h.Api.Verify(x => x.Mcp_GetAccessAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Regression: resetting must not silently swallow an unexpected failure while rebuilding
    /// the card. A failure of the card-record construction propagates to the caller instead of
    /// leaving an undiagnosed, seemingly ineffective reset.
    /// </summary>
    [Fact]
    public async Task Reset_WhenCardRebuildFails_ExceptionIsNotSwallowed()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction);
        var services = new ServiceCollection();
        var api = new Mock<IApiClient>();
        var confirm = new Mock<IConfirmationService>();
        services.AddSingleton(confirm.Object);
        services.AddSingleton(api.Object);
        // Intentionally no IStringLocalizer<Pages>: BuildCardRecord then fails inside reset.
        api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);
        var vm = new McpAccessCardViewModel(services.BuildServiceProvider(), api.Object);
        await vm.LoadAsync(id);
        Assert.NotNull(vm.Access);
        SetPending(vm, "Mcp_Card_Description", "pending");

        var reset = FindAction(vm, "Reset");
        Assert.False(reset.Disabled);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await reset.Callback!());
    }

    /// <summary>
    /// Without a loaded access the Reset action is disabled; invoking its callback directly
    /// must not throw and must leave the state unchanged.
    /// </summary>
    [Fact]
    public void Reset_WithoutAccess_DisabledAndNoThrow()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction);
        var h = CreateVm(id, detail);

        var reset = FindAction(h.Vm, "Reset");
        Assert.True(reset.Disabled);

        var task = reset.Callback!();
        Assert.Equal(Task.CompletedTask, task);
        Assert.False(h.Vm.HasPendingChanges);
    }

    // ---------- Exclusive operation protection of the immediate actions ----------

    /// <summary>
    /// While a token rotation is in flight the busy lock blocks the central save, a status
    /// switch and a second rotation in the other direction — no parallel writes or reloads.
    /// </summary>
    [Fact]
    public async Task RotateToken_BusyLock_BlocksSaveAndStatusActions()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);

        var gate = new TaskCompletionSource<McpAccessRotatedDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Api.Setup(x => x.Mcp_RotateTokenAsync(id, It.IsAny<CancellationToken>()))
            .Returns(gate.Task);
        h.Api.Setup(x => x.Mcp_DeactivateAccessAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var rotation = h.Vm.RotateTokenAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 50 && !h.Vm.IsSaving; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        Assert.True(h.Vm.IsSaving);

        Assert.False(await h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.DeactivateAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.RevokeAsync(TestContext.Current.CancellationToken));
        // Exactly the one rotation confirmation ran — the blocked actions never asked.
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_DeactivateAccessAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        gate.SetResult(new McpAccessRotatedDto(id, "plain-token", DateTime.UtcNow));

        Assert.True(await rotation);
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// While the central save is in flight the immediate actions are blocked before their
    /// confirmation — the exclusion works in both directions.
    /// </summary>
    [Fact]
    public async Task SaveAsync_BusyLock_BlocksRotateAndStatusChange()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "new description");

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .Returns(gate.Task);

        var save = h.Vm.SaveAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 50 && !h.Vm.IsSaving; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        Assert.True(h.Vm.IsSaving);
        h.Confirm.Invocations.Clear();

        Assert.False(await h.Vm.RotateTokenAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.ActivateAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.DeactivateAsync(TestContext.Current.CancellationToken));
        Assert.False(await h.Vm.RevokeAsync(TestContext.Current.CancellationToken));
        // No immediate action even reached its confirmation while the save was in flight.
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_RotateTokenAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_ActivateAccessAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_DeactivateAccessAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        gate.SetResult(true);

        Assert.True(await save);
        Assert.False(h.Vm.IsSaving);
    }

    // ---------- Partial-success semantics of the first executed step ----------

    /// <summary>
    /// Only the matrix is dirty and the scope write fails: the first actually executed
    /// persistence step failed, so nothing persisted — the error is a normal failure without
    /// the false partial-success claim, the draft stays dirty and no reload happens.
    /// </summary>
    [Fact]
    public async Task SaveAsync_OnlyMatrixDirty_ScopeFailure_IsNoPartialSuccess()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(h.Vm.LastError));
        Assert.True(h.Vm.IsMatrixDirty);
        // No reload: nothing persisted, so the server state still matches the draft baseline.
        h.Api.Verify(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Only the grants are dirty and the grant write fails: normal error without a false
    /// partial-success claim, the grant draft stays dirty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_OnlyGrantsDirty_GrantFailure_IsNoPartialSuccess()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.True(h.Vm.IsGrantsDirty);
        h.Api.Verify(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// The first dirty filter row fails: nothing was written at all, so the failure is a normal
    /// error without partial-success claim; the second row is never attempted and both rows
    /// stay dirty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_FirstFilterRowFails_IsNoPartialSuccess_AndSkipsRemainingRows()
    {
        var id = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Accounts, McpRightKind.Read, first),
                Scope(McpDataType.Contacts, McpRightKind.Read, second)
            }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeFilter(first, "AccountTypes", "0");
        h.Vm.ToggleScopeFilter(second, "AccountTypes", "1");

        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, first, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.True(h.Vm.Drafts.IsFilterDirty(first));
        Assert.True(h.Vm.Drafts.IsFilterDirty(second));
        h.Api.Verify(x => x.Mcp_SetFiltersAsync(id, second, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        h.Api.Verify(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// A successful first filter row followed by a failing second row is a genuine partial
    /// success — the row-wise progress tracking must not break the existing semantics.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SecondFilterRowFails_RemainsPartialSuccess()
    {
        var id = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                Scope(McpDataType.Accounts, McpRightKind.Read, first),
                Scope(McpDataType.Contacts, McpRightKind.Read, second)
            });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeFilter(first, "AccountTypes", "0");
        h.Vm.ToggleScopeFilter(second, "AccountTypes", "1");
        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, first, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        h.Api.Setup(x => x.Mcp_SetFiltersAsync(id, second, It.IsAny<McpFilterSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[]
            {
                new McpAccessScopeDto(first, (short)McpDataType.Accounts, (short)McpRightKind.Read, "0", null, null, null, null),
                Scope(McpDataType.Contacts, McpRightKind.Read, second)
            });

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
    }

    // ---------- StartIndividualEditAsync seeding failure ----------

    /// <summary>
    /// When the level update persists but the profile seeding reports not-found
    /// (<c>Mcp_SetScopesAsync</c> returns <c>false</c>), the operation must not report success:
    /// the transmitted card values are dropped snapshot-aware, the card reloads and a clear
    /// partial failure is shown.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_SetScopesReturnsFalse_ReportsPartialFailureNotSuccess()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "carried-over");
        // The server after the level switch: individual level, but no seeded rows.
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(h.Vm.LastError));
        // The transmitted card values were persisted by the update and must not reappear.
        Assert.DoesNotContain("Mcp_Card_Description", h.Vm.PendingFieldValues.Keys);
        // The real state was reloaded after the partial failure.
        h.Api.Verify(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()), Times.AtLeast(2));
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// Regression: when the seeding reports not-found and the verification reload confirms the
    /// record is gone (fresh <c>null</c> detail), the access verifiably does not exist — the
    /// partial-success claim „already saved areas are effective" would be objectively false,
    /// so the notfound-specific error is authoritative.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_SetScopesReturnsFalse_ReloadNull_ReportsNotFound()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        // The record vanished server-side: the verification reload finds nothing.
        h.ServerDetail = null!;

        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_NotFound", h.Vm.LastErrorCode);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.Null(h.Vm.Access);
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// Regression: when the seeding reports not-found and the verification reload itself
    /// fails, the previously loaded detail is stale and must not count as an existence proof.
    /// The fresh reload failure message is authoritative — never the partial-success claim.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_SetScopesReturnsFalse_ReloadThrows_ReportsReloadFailure()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Assistent, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        h.Api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("verification reload unavailable"));

        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.Contains("verification reload unavailable", h.Vm.LastError);
        Assert.Null(h.Vm.Access);
        Assert.False(h.Vm.IsSaving);
    }

    // ---------- Cancellation and authentication failures are no fachliche Bereichsfehler ----------

    /// <summary>
    /// A cancellation inside a persistence step propagates out of the save instead of being
    /// converted into a retryable area failure or partial success; the busy lock is released.
    /// </summary>
    [Fact]
    public async Task SaveAsync_CancellationDuringScopeStep_Propagates()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// An authentication failure inside a persistence step propagates so the authentication
    /// redirect machinery can handle it — it must never surface as a partial success.
    /// </summary>
    [Fact]
    public async Task SaveAsync_AuthenticationFailureDuringScopeStep_Propagates()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ApiAuthenticationRequiredException(System.Net.HttpStatusCode.Unauthorized, null, null));

        await Assert.ThrowsAsync<ApiAuthenticationRequiredException>(
            () => h.Vm.SaveAsync(TestContext.Current.CancellationToken));
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.False(h.Vm.IsSaving);
    }

    /// <summary>
    /// Cancellation during token rotation propagates instead of becoming a card error; the
    /// busy lock is released so later operations can run.
    /// </summary>
    [Fact]
    public async Task RotateToken_Cancellation_Propagates()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Api.Setup(x => x.Mcp_RotateTokenAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => h.Vm.RotateTokenAsync(TestContext.Current.CancellationToken));
        Assert.False(h.Vm.IsSaving);
    }

    // ---------- NotFound vs. echte API-Fehler in der Save-Orchestrierung ----------

    /// <summary>
    /// The contractual <c>false</c> of the scope endpoint means NotFound: the first executed
    /// step failing this way must surface the specific <c>Err_NotFound</c> — not a stale or
    /// generic error — and must not be dressed up as a partial success.
    /// </summary>
    [Fact]
    public async Task SaveAsync_FirstScopeStepReturnsFalse_ReportsNotFound()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_NotFound", h.Vm.LastErrorCode);
        Assert.True(h.Vm.IsMatrixDirty);
    }

    /// <summary>
    /// The contractual <c>false</c> of the grant endpoint means NotFound: the first executed
    /// step failing this way must surface the specific <c>Err_NotFound</c>.
    /// </summary>
    [Fact]
    public async Task SaveAsync_FirstGrantStepReturnsFalse_ReportsNotFound()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.Granular,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_NotFound", h.Vm.LastErrorCode);
        Assert.True(h.Vm.IsGrantsDirty);
    }

    /// <summary>
    /// A real API failure (exception) of the first executed step is no NotFound: the fresh
    /// exception information surfaces instead of the notfound-specific error.
    /// </summary>
    [Fact]
    public async Task SaveAsync_FirstScopeStepThrows_ReportsFailureNotNotFound()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("server exploded"));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.NotEqual("Err_NotFound", h.Vm.LastErrorCode);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        Assert.Contains("server exploded", h.Vm.LastError);
        Assert.True(h.Vm.IsMatrixDirty);
    }

    /// <summary>
    /// Regression: a transport-side <see cref="HttpRequestException"/> has no response status,
    /// so <c>IApiClient.LastError</c> cannot belong to this failure and may be stale. The
    /// exception message must be reported instead of the stale response details.
    /// </summary>
    [Fact]
    public async Task SaveAsync_TransportFailureWithoutStatus_UsesExceptionMessageNotStaleLastError()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.SetupGet(x => x.LastError).Returns("stale validation failure");
        h.Api.SetupGet(x => x.LastErrorCode).Returns("Err_StaleValidation");
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("connection reset before response"));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Null(h.Vm.LastErrorCode);
        Assert.Contains("connection reset before response", h.Vm.LastError);
        Assert.DoesNotContain("stale validation failure", h.Vm.LastError);
    }

    /// <summary>
    /// A <see cref="HttpRequestException"/> carrying a response status is response-related;
    /// only in that case may the freshly captured API error details be preferred over the
    /// generic exception message.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ResponseFailureWithStatus_UsesApiErrorDetails()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.SetupGet(x => x.LastError).Returns("fresh response failure");
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("http failure", null, System.Net.HttpStatusCode.BadRequest));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Null(h.Vm.LastErrorCode);
        Assert.Contains("fresh response failure", h.Vm.LastError);
    }

    /// <summary>
    /// Regression: the card-update step must follow the same freshness rule as the scope,
    /// filter and grant steps. A transport-side <see cref="HttpRequestException"/> has no
    /// response status, so a stale <c>IApiClient.LastError</c> of an earlier, unrelated
    /// response must not surface — the exception message is authoritative.
    /// </summary>
    [Fact]
    public async Task SaveAsync_CardUpdateTransportFailure_UsesExceptionMessageNotStaleLastError()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);
        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Api.SetupGet(x => x.LastError).Returns("stale validation failure");
        h.Api.SetupGet(x => x.LastErrorCode).Returns("Err_StaleValidation");
        h.Api.Setup(x => x.Mcp_UpdateAccessAsync(id, It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("connection reset before response"));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Null(h.Vm.LastErrorCode);
        Assert.Contains("connection reset before response", h.Vm.LastError);
        Assert.DoesNotContain("stale validation failure", h.Vm.LastError);
    }

    /// <summary>
    /// Regression: a persisted level/mode change followed by a failing grant step and a
    /// failing verification reload must not produce the retry-safe partial-success claim —
    /// the baseline was never refreshed, so a retry would fall back to stale level/mode
    /// values. Instead a clear reload failure is reported, the detail stays unloaded and a
    /// retry of the save is blocked.
    /// </summary>
    [Fact]
    public async Task SaveAsync_PartialSave_ReloadFailure_ReportsReloadFailureAndBlocksRetry()
    {
        var id = Guid.NewGuid();
        var scopeId = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, scopeId) }));
        await h.Vm.LoadAsync(id);

        // Card update carries the approval-mode switch to Granular; the grant draft is the
        // follow-up step that fails after the card update already persisted.
        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.Granular));
        h.Vm.ToggleGrantCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetApprovalGrantsAsync(id, It.IsAny<McpApprovalGrantSetRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("grant step unavailable"));
        // The verification reload fails as well — the fresh baseline never arrives.
        h.Api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("reload unavailable"));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_ReloadFailed", h.Vm.LastErrorCode);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
        // The stale detail was invalidated and no fresh detail arrived — a retry of the save
        // is blocked because the baseline is unknown.
        Assert.Null(h.Vm.Access);
        var retry = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);
        Assert.False(retry);
    }

    /// <summary>
    /// NotFound at the scope step after the card update already persisted: when the reload
    /// shows the overall record no longer exists, the partial-success claim „already saved
    /// areas are effective" would be objectively false — the error must be the
    /// notfound-specific one, never <c>Err_Mcp_PartialSave</c>.
    /// </summary>
    [Fact]
    public async Task SaveAsync_NotFoundAfterSuccessfulCardUpdate_VanishedAccess_NoPartialSuccessClaim()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        // The access vanished server-side: the reload after the failed step finds nothing.
        h.ServerDetail = null!;

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_NotFound", h.Vm.LastErrorCode);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
    }

    /// <summary>
    /// NotFound at the scope step after the card update already persisted: when the reload
    /// verifies the overall record still exists, the persisted card update is verifiably
    /// effective — the partial-success message naming the failed area is permissible.
    /// </summary>
    [Fact]
    public async Task SaveAsync_NotFoundAfterSuccessfulCardUpdate_AccessStillExists_PartialSuccessAllowed()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        // The access still exists server-side and carries the persisted card update.
        h.ServerDetail = Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) });

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
    }

    /// <summary>
    /// Regression: when the verification reload after a NotFound itself fails, the previously
    /// loaded detail is stale and must not count as an existence proof. Without a fresh,
    /// non-null detail the partial-success claim „already saved areas are effective" is not
    /// verified and the notfound-specific error remains authoritative.
    /// </summary>
    [Fact]
    public async Task SaveAsync_NotFoundAfterSuccessfulCardUpdate_ReloadFailure_NoPartialSuccessClaim()
    {
        var id = Guid.NewGuid();
        var h = CreateVm(id, Detail(id, McpAccessLevel.Individuell, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read, Guid.NewGuid()) }));
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_Description", "new description");
        h.Vm.ToggleScopeCell(McpDataType.Contacts, McpRightKind.Read);
        h.Api.Setup(x => x.Mcp_SetScopesAsync(id, It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        h.Api.Setup(x => x.Mcp_GetAccessAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("verification reload unavailable"));

        var ok = await h.Vm.SaveAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("Err_NotFound", h.Vm.LastErrorCode);
        Assert.NotEqual("Err_Mcp_PartialSave", h.Vm.LastErrorCode);
    }

    // ---------- StartIndividualEditAsync: PreApproved critical confirmation ----------

    /// <summary>
    /// Regression: a standard-level access whose resulting (seeded) profile grants Book or
    /// Delete must not persist a pending <c>PreApproved</c> approval mode through the
    /// „Von Vorlage anpassen" special case without the central critical confirmation —
    /// the same resulting state requires it in <c>SaveAsync</c>.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_PendingPreApprovedWithBookProfile_RequestsCriticalConfirmation()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Buchhalter, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.StatementDrafts, McpRightKind.Book) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(
            It.Is<ConfirmationRequest>(r =>
                r.Severity == ConfirmationSeverity.Critical
                && r.TitleResourceKey == "Confirmation_McpPreApproved_Title"),
            It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(id,
            It.Is<McpAccessUpdateRequest>(r => r.ApprovalMode == (short)McpApprovalMode.PreApproved),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Regression: the special case must evaluate exactly the tuple set it subsequently seeds
    /// (the loaded effective scopes), not a diverging dirty matrix draft. Even in the supported
    /// conflict state — Book removed in a dirty matrix and the level reverted to Buchhalter —
    /// the seeded Buchhalter profile still contains Book, so a pending PreApproved switch
    /// requires the critical confirmation before the first API call.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_PreApprovedCheck_UsesSeedScopesNotDirtyMatrix()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Buchhalter, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.StatementDrafts, McpRightKind.Book) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        var persistedLevelText = h.Vm.CardRecord!.Fields.First(f => f.LabelKey == "Mcp_Card_Level").Text!;

        SetPending(h.Vm, "Mcp_Card_Level", nameof(McpAccessLevel.Individuell));
        h.Vm.ToggleScopeCell(McpDataType.StatementDrafts, McpRightKind.Book);
        SetPending(h.Vm, "Mcp_Card_Level", persistedLevelText);
        Assert.DoesNotContain("Mcp_Card_Level", h.Vm.PendingFieldValues.Keys);
        Assert.True(h.Vm.IsMatrixDirty);
        Assert.False(h.Vm.Drafts.MatrixDraftContains((short)McpDataType.StatementDrafts, (short)McpRightKind.Book));
        h.Confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(
            It.Is<ConfirmationRequest>(r =>
                r.Severity == ConfirmationSeverity.Critical
                && r.TitleResourceKey == "Confirmation_McpPreApproved_Title"),
            It.IsAny<CancellationToken>()), Times.Once);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
        h.Api.Verify(x => x.Mcp_SetScopesAsync(It.IsAny<Guid>(), It.IsAny<McpScopeSetRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Regression: cancelling the critical confirmation aborts the special case before the
    /// first API call — no update may reach the server.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_PendingPreApprovedConfirmationCancelled_AbortsBeforeUpdate()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Buchhalter, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.StatementDrafts, McpRightKind.Book) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Confirm.Setup(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.False(ok);
        h.Api.Verify(x => x.Mcp_UpdateAccessAsync(It.IsAny<Guid>(), It.IsAny<McpAccessUpdateRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// A pending <c>PreApproved</c> mode whose resulting profile grants no Book/Delete right
    /// (read-only profile) persists through the special case without any confirmation.
    /// </summary>
    [Fact]
    public async Task StartIndividualEdit_PendingPreApprovedWithoutWriteRights_NoConfirmation()
    {
        var id = Guid.NewGuid();
        var detail = Detail(id, McpAccessLevel.Analyse, McpApprovalMode.PerAction,
            new[] { Scope(McpDataType.Postings, McpRightKind.Read) });
        var h = CreateVm(id, detail);
        await h.Vm.LoadAsync(id);
        h.Confirm.Invocations.Clear();

        SetPending(h.Vm, "Mcp_Card_ApprovalMode", nameof(McpApprovalMode.PreApproved));
        var ok = await h.Vm.StartIndividualEditAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        h.Confirm.Verify(x => x.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
