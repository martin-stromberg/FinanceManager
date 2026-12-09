using Bunit;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web;
using FinanceManager.Web.ViewModels.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Focused rendering tests of <see cref="McpAuditPanel"/> after the Issue #672 inline-style
/// migration (Paket 5b): the server-rendered markup must not contain any <c>style</c>
/// attributes, and the discrete state colors (category badge, result status, filter toggle,
/// integrity verdict) are transported by modifier classes instead of inline values.
/// No geometry is asserted (that is covered by the visual same-engine comparison).
/// </summary>
public sealed class McpAuditPanelTests : BunitContext
{
    private sealed class EchoLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments]
            => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static (McpAuditViewModel vm, Mock<IApiClient> api) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(EchoLocalizer<>));
        var api = new Mock<IApiClient>();
        services.AddSingleton(api.Object);
        var vm = new McpAuditViewModel(services.BuildServiceProvider(), api.Object);
        return (vm, api);
    }

    private static McpAuditEntryListItemDto Item(Guid id, short category, string result, DateTime? utc = null)
        => new(id, utc ?? DateTime.UtcNow, 1, category, "ToolCall", result,
            Guid.NewGuid(), "acc", "fm_postings_query", null, "McpEndpoint", 10, 3, 0);

    private void RegisterServices()
    {
        Services.AddSingleton<IStringLocalizer<Pages>>(new EchoLocalizer<Pages>());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>The timeline markup contains no inline style attributes at all.</summary>
    [Fact]
    public async Task RenderedMarkup_ContainsNoStyleAttributes()
    {
        RegisterServices();
        var (vm, api) = CreateVm();
        api.Setup(a => a.Mcp_ListAccessesAsync(null, 0, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessListItemDto>());
        api.Setup(a => a.Mcp_ListAuditEntriesAsync(null, null, null, null, null, null, null, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Item(Guid.NewGuid(), 0, "Success") });
        await vm.LoadAsync(Guid.Empty);

        var cut = Render<McpAuditPanel>(p => p.Add(x => x.Provider, vm));

        Assert.Empty(cut.FindAll("[style]"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-filters"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-entry"));
    }

    /// <summary>Category badges carry the discrete modifier classes matching the former inline colors.</summary>
    [Fact]
    public async Task CategoryBadges_UseModifierClasses()
    {
        RegisterServices();
        var entries = new[]
        {
            Item(Guid.NewGuid(), 0, "Success"),   // ToolCall: neutral, no modifier
            Item(Guid.NewGuid(), 1, "Success"),   // DataChange
            Item(Guid.NewGuid(), 3, "Success"),   // ApprovalEvent
            Item(Guid.NewGuid(), 4, "Denied")     // SecurityEvent
        };
        var (vm, api) = CreateVm();
        api.Setup(a => a.Mcp_ListAccessesAsync(null, 0, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessListItemDto>());
        api.Setup(a => a.Mcp_ListAuditEntriesAsync(null, null, null, null, null, null, null, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
        await vm.LoadAsync(Guid.Empty);

        var cut = Render<McpAuditPanel>(p => p.Add(x => x.Provider, vm));

        var badges = cut.FindAll(".mcp-audit-category-badge");
        Assert.Equal(4, badges.Count);
        Assert.Single(cut.FindAll(".mcp-audit-category-badge.mcp-audit-category--datachange"));
        Assert.Single(cut.FindAll(".mcp-audit-category-badge.mcp-audit-category--approvalevent"));
        Assert.Single(cut.FindAll(".mcp-audit-category-badge.mcp-audit-category--securityevent"));
        // ToolCall is neutral: badge base class only, no category modifier.
        var neutral = badges.First(b => !b.ClassList.Any(c => c.StartsWith("mcp-audit-category--", StringComparison.Ordinal)));
        Assert.NotNull(neutral);
    }

    /// <summary>Success results carry the is-success modifier; other results do not.</summary>
    [Fact]
    public async Task ResultStatus_UsesSuccessModifier()
    {
        RegisterServices();
        var (vm, api) = CreateVm();
        api.Setup(a => a.Mcp_ListAccessesAsync(null, 0, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessListItemDto>());
        api.Setup(a => a.Mcp_ListAuditEntriesAsync(null, null, null, null, null, null, null, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Item(Guid.NewGuid(), 0, "Success"), Item(Guid.NewGuid(), 0, "Denied") });
        await vm.LoadAsync(Guid.Empty);

        var cut = Render<McpAuditPanel>(p => p.Add(x => x.Provider, vm));

        Assert.Single(cut.FindAll(".mcp-audit-entry-result.is-success"));
        Assert.Equal(2, cut.FindAll(".mcp-audit-entry-result").Count);
    }

    /// <summary>The "nur Verweigertes" toggle carries the is-active class when the filter is set.</summary>
    [Fact]
    public async Task OnlyDeniedToggle_HasActiveModifier_WhenDeniedFilterSet()
    {
        RegisterServices();
        var (vm, api) = CreateVm();
        api.Setup(a => a.Mcp_ListAccessesAsync(null, 0, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessListItemDto>());
        api.Setup(a => a.Mcp_ListAuditEntriesAsync(null, null, null, null, null, null, null, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAuditEntryListItemDto>());
        await vm.LoadAsync(Guid.Empty);
        vm.SetFilterResult("Denied");

        var cut = Render<McpAuditPanel>(p => p.Add(x => x.Provider, vm));

        Assert.Single(cut.FindAll(".mcp-audit-filter-actions .btn.is-active"));
        Assert.Empty(cut.FindAll("[style]"));
    }

    /// <summary>The expanded detail renders the semantic detail/change/payload structures without inline styles.</summary>
    [Fact]
    public async Task ExpandedDetail_RendersSemanticStructures()
    {
        RegisterServices();
        var id = Guid.NewGuid();
        var detail = new McpAuditEntryDetailDto(id, DateTime.UtcNow, 1, 0, "ToolCall", "Success",
            Guid.NewGuid(), "acc", "fm_postings_query", "katalog-v1", "McpEndpoint",
            null, null, 10, 3, "{\"a\":1}", null, null, "hash",
            new[] { new McpAuditChangeDto("Posting", Guid.NewGuid(), "ContactId", null, "x") },
            DateTime.UtcNow);
        var (vm, api) = CreateVm();
        api.Setup(a => a.Mcp_ListAccessesAsync(null, 0, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<McpAccessListItemDto>());
        api.Setup(a => a.Mcp_ListAuditEntriesAsync(null, null, null, null, null, null, null, 0, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Item(id, 0, "Success") });
        api.Setup(a => a.Mcp_GetAuditEntryAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(detail);
        await vm.LoadAsync(Guid.Empty);
        await vm.ToggleDetailsAsync(id);

        var cut = Render<McpAuditPanel>(p => p.Add(x => x.Provider, vm));

        Assert.Empty(cut.FindAll("[style]"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-detail"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-detail-table"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-changes-table"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-change-value"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-payload"));
        Assert.NotEmpty(cut.FindAll(".mcp-audit-detail-hash"));
    }

    /// <summary>The category modifier mapping mirrors the former CategoryColor mapping exactly.</summary>
    /// <param name="category">The numeric audit category value.</param>
    /// <param name="expected">The expected CSS modifier class.</param>
    [Theory]
    [InlineData(0, "")]   // ToolCall: neutral
    [InlineData(1, "mcp-audit-category--datachange")]
    [InlineData(2, "")]   // AccessEvent: neutral
    [InlineData(3, "mcp-audit-category--approvalevent")]
    [InlineData(4, "mcp-audit-category--securityevent")]
    public void CategoryCssClass_MatchesFormerColorMapping(short category, string expected)
    {
        Assert.Equal(expected, McpAuditText.CategoryCssClass(category));
    }
}
