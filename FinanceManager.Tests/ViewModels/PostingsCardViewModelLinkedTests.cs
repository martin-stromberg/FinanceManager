using FinanceManager.Application;
using FinanceManager.Domain.Attachments;
using FinanceManager.Shared;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Postings.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Unit tests for the linked-information ribbon actions in <see cref="PostingsCardViewModel"/>.
/// Covers the URL payloads fired via the generic <c>OpenPostings</c> action, the
/// <c>OpenAttachments</c> overlay spec, and the disabled-state constellations of the five actions.
/// </summary>
public sealed class PostingsCardViewModelLinkedTests
{
    // ──────────────────────────────────────────────────────────────────────────
    // Infrastructure helpers
    // ──────────────────────────────────────────────────────────────────────────

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = new("11111111-0000-0000-0000-000000000001");
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private static (PostingsCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        var sp = services.BuildServiceProvider();
        var vm = new PostingsCardViewModel(sp);
        return (vm, apiMock);
    }

    private static PostingServiceDto BuildPostingDto(
        Guid? id = null,
        Guid? accountId = null,
        Guid? contactId = null,
        Guid? savingsPlanId = null,
        Guid? securityId = null,
        bool withAccount = true)
    {
        if (withAccount)
        {
            accountId ??= Guid.NewGuid();
        }

        return new PostingServiceDto(
            Id: id ?? Guid.NewGuid(),
            BookingDate: new DateTime(2025, 1, 15),
            ValutaDate: new DateTime(2025, 1, 15),
            Amount: 100m,
            Kind: PostingKind.Bank,
            AccountId: accountId,
            ContactId: contactId,
            SavingsPlanId: savingsPlanId,
            SecurityId: securityId,
            SourceId: Guid.NewGuid(),
            Subject: "Test Posting",
            RecipientName: "Recipient",
            Description: null,
            SecuritySubType: null,
            Quantity: null,
            GroupId: Guid.NewGuid(),
            LinkedPostingId: null,
            LinkedPostingKind: null,
            LinkedPostingAccountId: null,
            LinkedPostingAccountSymbolAttachmentId: null,
            LinkedPostingAccountName: null,
            BankPostingAccountId: null,
            BankPostingAccountSymbolAttachmentId: null,
            BankPostingAccountName: null,
            IsReversed: false,
            IsReversal: false,
            ReversedByPostingId: null,
            ReversalForPostingId: null);
    }

    private static UiRibbonAction? FindLinkedAction(PostingsCardViewModel vm, string id)
    {
        var localizer = new DummyLocalizer();
        var registers = vm.GetRibbonRegisters(localizer);
        return registers?
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .SingleOrDefault(a => a.Id == id);
    }

    private static List<BaseViewModel.UiActionEventArgs> CaptureUiActions(PostingsCardViewModel vm)
    {
        var events = new List<BaseViewModel.UiActionEventArgs>();
        vm.UiActionRequested += (_, e) =>
        {
            if (e != null)
            {
                events.Add(e);
            }
        };
        return events;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Tests
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The "OpenAccount" ribbon action fires the generic "OpenPostings" action with the
    /// account card URL as payload.
    /// </summary>
    [Fact]
    public async Task OpenAccount_ShouldFireOpenPostings_WithAccountCardUrl()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId, accountId: accountId));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenAccount");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/accounts/{accountId}", evt.Payload, StringComparison.Ordinal);
    }

    /// <summary>
    /// The "OpenContact" ribbon action fires the generic "OpenPostings" action with the
    /// contact card URL as payload.
    /// </summary>
    [Fact]
    public async Task OpenContact_ShouldFireOpenPostings_WithContactCardUrl()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId, contactId: contactId));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenContact");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/contacts/{contactId}", evt.Payload, StringComparison.Ordinal);
    }

    /// <summary>
    /// The "OpenSavingsPlan" ribbon action fires the generic "OpenPostings" action with the
    /// savings plan card URL as payload.
    /// </summary>
    [Fact]
    public async Task OpenSavingsPlan_ShouldFireOpenPostings_WithSavingsPlanCardUrl()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var savingsPlanId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId, savingsPlanId: savingsPlanId));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenSavingsPlan");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/savings-plans/{savingsPlanId}", evt.Payload, StringComparison.Ordinal);
    }

    /// <summary>
    /// The "OpenSecurity" ribbon action fires the generic "OpenPostings" action with the
    /// security card URL as payload.
    /// </summary>
    [Fact]
    public async Task OpenSecurity_ShouldFireOpenPostings_WithSecurityCardUrl()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var securityId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId, securityId: securityId));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenSecurity");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/securities/{securityId}", evt.Payload, StringComparison.Ordinal);
    }

    /// <summary>
    /// The "OpenAttachments" ribbon action fires an "OpenAttachments" action whose payload object is a
    /// <see cref="BaseViewModel.UiOverlaySpec"/> describing the <see cref="AttachmentsPanel"/> for the
    /// loaded posting (<see cref="AttachmentEntityKind.Posting"/>, <c>ParentId</c> = posting id).
    /// </summary>
    [Fact]
    public async Task OpenAttachments_ShouldFireOverlaySpec_ForPosting()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenAttachments");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenAttachments", evt.Action);
        var spec = Assert.IsType<BaseViewModel.UiOverlaySpec>(evt.PayloadObject);
        Assert.Equal(typeof(AttachmentsPanel), spec.ComponentType);
        Assert.NotNull(spec.Parameters);
        Assert.Equal(AttachmentEntityKind.Posting, spec.Parameters!["ParentKind"]);
        Assert.Equal(postingId, spec.Parameters["ParentId"]);
    }

    /// <summary>
    /// The linked navigation actions are disabled when their respective link id is not set on
    /// the loaded posting.
    /// </summary>
    [Fact]
    public async Task LinkedNavigationActions_ShouldBeDisabled_WhenLinkMissing()
    {
        // Arrange — posting without contact/savings-plan/security links
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId));

        // Act
        await vm.InitializeAsync(postingId);

        // Assert — only the account link exists
        TestAssert.WithContext("the account link is set", () =>
        // Assert — only the account link exists
        Assert.False(FindLinkedAction(vm, "OpenAccount")!.Disabled));
        TestAssert.WithContext("the contact link is missing", () => Assert.True(FindLinkedAction(vm, "OpenContact")!.Disabled));
        TestAssert.WithContext("the savings plan link is missing", () => Assert.True(FindLinkedAction(vm, "OpenSavingsPlan")!.Disabled));
        TestAssert.WithContext("the security link is missing", () => Assert.True(FindLinkedAction(vm, "OpenSecurity")!.Disabled));
    }

    /// <summary>
    /// The linked navigation actions are enabled when their respective link id is set on
    /// the loaded posting.
    /// </summary>
    [Fact]
    public async Task LinkedNavigationActions_ShouldBeEnabled_WhenLinkPresent()
    {
        // Arrange — posting with all links set
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(
                    id: postingId,
                    contactId: Guid.NewGuid(),
                    savingsPlanId: Guid.NewGuid(),
                    securityId: Guid.NewGuid()));

        // Act
        await vm.InitializeAsync(postingId);

        // Assert — every linked navigation action is enabled
        Assert.False(FindLinkedAction(vm, "OpenAccount")!.Disabled);
        Assert.False(FindLinkedAction(vm, "OpenContact")!.Disabled);
        Assert.False(FindLinkedAction(vm, "OpenSavingsPlan")!.Disabled);
        Assert.False(FindLinkedAction(vm, "OpenSecurity")!.Disabled);
    }

    /// <summary>
    /// When no posting is loaded (for example after <c>InitializeAsync(Guid.Empty)</c>), all five
    /// linked actions — including "OpenAttachments" — are disabled so that no action can fire.
    /// </summary>
    [Fact]
    public async Task OpenAttachments_ShouldBeDisabled_WhenPostingNotLoaded()
    {
        // Arrange
        var (vm, _) = CreateVm();

        // Act
        await vm.InitializeAsync(Guid.Empty);

        // Assert
        Assert.True(FindLinkedAction(vm, "OpenAccount")!.Disabled);
        Assert.True(FindLinkedAction(vm, "OpenContact")!.Disabled);
        Assert.True(FindLinkedAction(vm, "OpenSavingsPlan")!.Disabled);
        Assert.True(FindLinkedAction(vm, "OpenSecurity")!.Disabled);
        TestAssert.WithContext("no attachments overlay may be opened without a loaded posting", () => Assert.True(FindLinkedAction(vm, "OpenAttachments")!.Disabled));
    }

    /// <summary>
    /// Without a reversal statement-draft reference the "OpenStatementDraft" action is hidden —
    /// where no statement draft can be linked, the action is not shown at all instead of
    /// remaining visible as an unexplained disabled element.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_OpenStatementDraft_Hidden_WhenNoStatementDraftId()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId));

        // Act
        await vm.InitializeAsync(postingId);

        // Assert
        var action = FindLinkedAction(vm, "OpenStatementDraft");
        Assert.NotNull(action);
        TestAssert.WithContext("no statement-draft reference means a hidden link", () => Assert.True(action!.Hidden));
    }

    /// <summary>
    /// With a reversal statement-draft reference the "OpenStatementDraft" action is enabled and its
    /// callback raises the generic "OpenPostings" action with an app-relative card URL payload that
    /// starts with <c>card/statement-drafts/{draftId}</c> — no leading slash, no absolute path.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var statementDraftId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId));
        vm.ReversalStatementDraftId = statementDraftId;

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act
        var action = FindLinkedAction(vm, "OpenStatementDraft");
        Assert.NotNull(action);
        Assert.False(action!.Disabled);
        TestAssert.WithContext("a statement-draft reference means a visible link", () => Assert.False(action.Hidden));
        await action.Callback!();

        // Assert
        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        var payload = Assert.IsType<string>(evt.Payload);
        TestAssert.WithContext("the payload is the app-relative statement-draft card URL", () =>
        {
            Assert.StartsWith($"card/statement-drafts/{statementDraftId}", payload, StringComparison.Ordinal);
            Assert.False(payload.StartsWith("/", StringComparison.Ordinal), "the payload must be app-relative, not root-absolute");
            Assert.DoesNotContain("://", payload, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Invoking a linked navigation callback directly while its link id is <c>null</c> (for example
    /// when the link was removed after the ribbon state was computed) raises no UI action at all.
    /// </summary>
    [Fact]
    public async Task LinkedNavigationCallback_ShouldNotFire_WhenLinkRemoved()
    {
        // Arrange — posting without a contact link: the OpenContact callback carries a null id
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(BuildPostingDto(id: postingId, contactId: null));

        var events = CaptureUiActions(vm);
        await vm.InitializeAsync(postingId);

        // Act — invoke the callback directly, bypassing the disabled-button guard
        var action = FindLinkedAction(vm, "OpenContact");
        Assert.NotNull(action);
        await action!.Callback!();

        // Assert
        TestAssert.WithContext("a null link id must not raise any UI action", () =>
        // Assert
        Assert.Empty(events));
    }
}
