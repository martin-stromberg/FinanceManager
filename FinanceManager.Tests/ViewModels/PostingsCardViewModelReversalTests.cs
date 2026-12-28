using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Postings.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Unit tests for reversal-related behaviour in <see cref="PostingsCardViewModel"/>.
/// Covers ribbon state, ReverseAsync navigation, and error propagation.
/// </summary>
public sealed class PostingsCardViewModelReversalTests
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

    private static void SetupValidValidation(Mock<IApiClient> apiMock)
    {
        // Default for every reversal test: the server-side validation passes, so the confirmation/
        // execution path stays reachable. Negative-path tests override this setup explicitly.
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalValidationDto(true, Array.Empty<string>()));
    }

    private static (PostingsCardViewModel vm, Mock<IApiClient> apiMock) CreateVm(
        Mock<FinanceManager.Web.Services.IConfirmationService>? confirmations = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        SetupValidValidation(apiMock);
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new FinanceManager.Web.Services.PagesStringLocalizer());
        if (confirmations != null)
        {
            services.AddSingleton(confirmations.Object);
        }
        var sp = services.BuildServiceProvider();
        var vm = new PostingsCardViewModel(sp);
        return (vm, apiMock);
    }

    private static string Resolve(string key)
        => new FinanceManager.Web.Services.PagesStringLocalizer()[key].Value;

    private static PostingServiceDto BuildPostingDto(
        Guid? id = null,
        bool isReversed = false,
        bool isReversal = false,
        Guid? reversedByPostingId = null,
        Guid? reversalForPostingId = null)
    {
        return new PostingServiceDto(
            Id: id ?? Guid.NewGuid(),
            BookingDate: new DateTime(2025, 1, 15),
            ValutaDate: new DateTime(2025, 1, 15),
            Amount: 100m,
            Kind: PostingKind.Bank,
            AccountId: Guid.NewGuid(),
            ContactId: null,
            SavingsPlanId: null,
            SecurityId: null,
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
            IsReversed: isReversed,
            IsReversal: isReversal,
            ReversedByPostingId: reversedByPostingId,
            ReversalForPostingId: reversalForPostingId);
    }

    private static UiRibbonAction? FindReverseAction(PostingsCardViewModel vm)
    {
        var localizer = new DummyLocalizer();
        var registers = vm.GetRibbonRegisters(localizer);
        return registers?
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .SingleOrDefault(a => a.Id == "Reverse");
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Tests
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// L28 – Ribbon "Reverse" action is enabled (Disabled == false) when the posting is neither
    /// reversed nor a reversal itself.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_ShouldBeEnabled_ForNormalPosting()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId, isReversed: false, isReversal: false);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);

        // Act
        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);

        // Assert
        Assert.NotNull(reverseAction);
        TestAssert.WithContext("the posting has not been reversed yet", () => Assert.False(reverseAction!.Disabled));
    }

    /// <summary>
    /// L29 – Ribbon "Reverse" action stays enabled when the posting has already been reversed:
    /// the click-time validation delivers the understandable reason instead of a tooltip-only
    /// permanent blockage, so no permanent disabled state exists anymore.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_Enabled_WhenPostingIsReversed()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var reversedById = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId, isReversed: true, reversedByPostingId: reversedById);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);

        // Act
        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);

        // Assert
        Assert.NotNull(reverseAction);
        TestAssert.WithContext("an already reversed posting keeps the action active — the click delivers the reason", () => Assert.False(reverseAction!.Disabled));
        TestAssert.WithContext("no tooltip-only explanation of a permanent state remains", () => Assert.Null(reverseAction!.Tooltip));
    }

    /// <summary>
    /// L30 – Ribbon "Reverse" action stays enabled when the posting is itself a reversal posting:
    /// the click-time validation delivers the understandable reason instead of a tooltip-only
    /// permanent blockage, so no permanent disabled state exists anymore.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_Enabled_WhenPostingIsReversal()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var originalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId, isReversal: true, reversalForPostingId: originalId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);

        // Act
        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);

        // Assert
        Assert.NotNull(reverseAction);
        TestAssert.WithContext("a reversal posting keeps the action active — the click delivers the reason", () => Assert.False(reverseAction!.Disabled));
        TestAssert.WithContext("no tooltip-only explanation of a permanent state remains", () => Assert.Null(reverseAction!.Tooltip));
    }

    /// <summary>
    /// Usability regression: while the posting is still loading (<c>Posting == null</c>) the Reverse
    /// ribbon action must not appear active-but-inert — it is disabled and carries the localized
    /// loading tooltip explaining why.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_DisabledWithLoadingTooltip_WhenPostingNotLoaded()
    {
        // Arrange – the load is genuinely in flight: the API call is gated and Loading == true
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        var loadGate = new TaskCompletionSource<PostingServiceDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .Returns(loadGate.Task);

        var loading = vm.InitializeAsync(postingId);
        try
        {
            // Act
            var reverseAction = FindReverseAction(vm);

            // Assert
            Assert.NotNull(reverseAction);
            TestAssert.WithContext("the action must not appear active while the posting is loading", () => Assert.True(reverseAction!.Disabled));
            TestAssert.WithContext("the disabled state must be explained by the loading tooltip", () => Assert.Equal("Ribbon_Reverse_Tooltip_Loading", reverseAction!.Tooltip));
        }
        finally
        {
            loadGate.TrySetResult(BuildPostingDto(id: postingId));
            await loading.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Usability regression: when loading has failed (the posting could not be loaded) nothing is
    /// loading anymore — the Reverse ribbon action stays disabled but must not claim the posting
    /// is still loading. No tooltip is set; the visible error state explains the situation.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_NoLoadingTooltip_WhenLoadFailed()
    {
        // Arrange – the API cannot deliver the posting (not found / error)
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync((PostingServiceDto?)null);
        apiMock.Setup(a => a.LastError).Returns("Posting not found");

        // Act
        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);

        // Assert
        Assert.NotNull(reverseAction);
        Assert.Null(vm.Posting);
        TestAssert.WithContext("the action must stay disabled when no posting could be loaded", () => Assert.True(reverseAction!.Disabled));
        TestAssert.WithContext("the loading tooltip must not be shown once loading is finished", () => Assert.Null(reverseAction!.Tooltip));
    }

    /// <summary>
    /// Usability regression: while a reversal is already in progress the Reverse ribbon action must
    /// be disabled with the localized in-progress tooltip instead of remaining seemingly active;
    /// once the reversal has finished, the action becomes enabled again for the still-loaded posting.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ReverseAction_DisabledWithInProgressTooltip_WhileReversalRuns()
    {
        // Arrange
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        var confirmationGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstConfirmationStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                firstConfirmationStarted.TrySetResult(true);
                return confirmationGate.Task;
            });
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalResultDto(
                   ReversedPostingIds: new[] { postingId },
                   CreatedReversalIds: new[] { reversalId },
                   StatementDraftId: Guid.NewGuid()));

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);

        var running = reverseAction!.Callback!();
        try
        {
            await firstConfirmationStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            // Act – re-evaluate the ribbon while the first reversal is still in progress
            var inProgressAction = FindReverseAction(vm);

            // Assert the in-progress state
            Assert.NotNull(inProgressAction);
            TestAssert.WithContext("the action must not appear active while a reversal is running", () => Assert.True(inProgressAction!.Disabled));
            TestAssert.WithContext("the disabled state must be explained by the in-progress tooltip", () => Assert.Equal("Ribbon_Reverse_Tooltip_InProgress", inProgressAction!.Tooltip));
        }
        finally
        {
            confirmationGate.TrySetResult(true);
            await running.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }

        // After completion the action must not remain stuck in the disabled in-progress state
        var finishedAction = FindReverseAction(vm);
        Assert.NotNull(finishedAction);
        TestAssert.WithContext("after the reversal completed the action must be enabled again for the loaded posting", () => Assert.False(finishedAction!.Disabled));
    }

    private static Mock<FinanceManager.Web.Services.IConfirmationService> CreateConfirmedConfirmationMock()
    {
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return confirmations;
    }

    private static (PostingsCardViewModel vm, Mock<IApiClient> apiMock, FinanceManager.Web.Services.ConfirmationService confirmations) CreateVmWithRealConfirmationService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        SetupValidValidation(apiMock);
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new FinanceManager.Web.Services.PagesStringLocalizer());
        var confirmations = new FinanceManager.Web.Services.ConfirmationService(
            apiMock.Object,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<FinanceManager.Web.Services.ConfirmationService>.Instance);
        services.AddSingleton<FinanceManager.Web.Services.IConfirmationService>(confirmations);
        var sp = services.BuildServiceProvider();
        return (new PostingsCardViewModel(sp), apiMock, confirmations);
    }

    /// <summary>
    /// L32 – When the confirmation is accepted and the API reversal call fails (returns null), LastError
    /// is populated from the API client's error properties and no navigation event is raised.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ShouldSetLastError_WhenApiFails()
    {
        // Arrange
        var (vm, apiMock) = CreateVm(CreateConfirmedConfirmationMock());
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync((ReversalResultDto?)null);
        apiMock.Setup(a => a.LastError).Returns("Already reversed");
        apiMock.Setup(a => a.LastErrorCode).Returns("ALREADY_REVERSED");

        bool navigationRaised = false;
        vm.UiActionRequested += (_, e) =>
        {
            if (e?.Action == "NavigateToPosting") navigationRaised = true;
        };

        await vm.InitializeAsync(postingId);

        // Act – invoke the Reverse ribbon callback
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        Assert.Equal("Already reversed", vm.LastError);
        TestAssert.WithContext("navigation must not occur when reversal fails", () => Assert.False(navigationRaised));
    }

    /// <summary>
    /// A rejection without a machine-readable error code falls back to the generic localized reversal
    /// feedback instead of exposing the raw problem-details text.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_RejectionWithoutErrorCode_UsesGenericLocalizedFeedback()
    {
        var (vm, apiMock) = CreateVm(CreateConfirmedConfirmationMock());
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync((ReversalResultDto?)null);
        apiMock.Setup(a => a.LastError).Returns("Not Found: The posting was not found.");

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        Assert.Equal("Error_ReverseNotPossible_Generic", vm.LastErrorCode);
        Assert.Equal(Resolve("Error_ReverseNotPossible_Generic"), vm.LastError);
        Assert.DoesNotContain("Not Found", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// A transport failure of the confirmed reversal falls back to the localized unhandled-error
    /// feedback instead of exposing the technical exception text.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ReverseCallThrows_UsesUnhandledLocalizedFeedback()
    {
        var (vm, apiMock) = CreateVm(CreateConfirmedConfirmationMock());
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ThrowsAsync(new HttpRequestException("The connection was closed before the response was received."));

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal(Resolve("Error_Unhandled"), vm.LastError);
        Assert.DoesNotContain("connection was closed", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// Regression test for the missing confirmation: when the user cancels the central confirmation
    /// dialog (<see cref="FinanceManager.Web.Services.IConfirmationService.ConfirmAsync"/> returns false),
    /// the reversal API must never be called, no navigation is raised and no error state is set.
    /// Fails before the fix because the implementation calls the API unconditionally.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi()
    {
        // Arrange
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);

        bool navigationRaised = false;
        vm.UiActionRequested += (_, e) =>
        {
            if (e?.Action == "NavigateToPosting") navigationRaised = true;
        };

        await vm.InitializeAsync(postingId);

        // Act – invoke the Reverse ribbon callback
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TestAssert.WithContext("navigation must not occur when the confirmation was cancelled", () => Assert.False(navigationRaised));
        TestAssert.WithContext("cancelling the confirmation must not surface an error", () => Assert.Null(vm.LastError));
    }

    /// <summary>
    /// L31 – When the user confirms the central confirmation dialog, the reversal request must carry the
    /// storno-specific resource keys, <see cref="FinanceManager.Web.Services.ConfirmationSeverity.Warning"/>
    /// and the posting-bound context id; exactly one API call follows and a NavigateToPosting UiAction is
    /// raised whose payload carries the first new reversal id together with the server-created statement
    /// draft id as a <c>statementDraft</c> query parameter, so the freshly built reversal card can link
    /// to the draft.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var reversalId = new Guid("CCCCCCCC-0000-0000-0000-000000000001");
        var statementDraftId = new Guid("DDDDDDDD-0000-0000-0000-000000000001");
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalResultDto(
                   ReversedPostingIds: new[] { postingId },
                   CreatedReversalIds: new[] { reversalId },
                   StatementDraftId: statementDraftId));

        string? capturedAction = null;
        string? capturedPayload = null;
        vm.UiActionRequested += (_, e) => { capturedAction = e?.Action; capturedPayload = e?.Payload; };

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(
            It.Is<FinanceManager.Web.Services.ConfirmationRequest>(r =>
                r.TitleResourceKey == "Confirmation_ReversePosting_Title"
                && r.MessageResourceKey == "Confirmation_ReversePosting_Message"
                && r.Severity == FinanceManager.Web.Services.ConfirmationSeverity.Warning
                && r.ContextId == $"ReversePosting:{postingId}"),
            It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("NavigateToPosting", capturedAction);
        Assert.Equal($"{reversalId}?statementDraft={statementDraftId}", capturedPayload);
    }

    /// <summary>
    /// When the API result contains no created reversal id, no NavigateToPosting action is raised —
    /// the card reloads in place instead of navigating with an empty target.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ConfirmedConfirmation_WithoutReversalId_DoesNotNavigate()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalResultDto(
                   ReversedPostingIds: new[] { postingId },
                   CreatedReversalIds: Array.Empty<Guid>(),
                   StatementDraftId: Guid.NewGuid()));

        var navigationRaised = false;
        vm.UiActionRequested += (_, e) =>
        {
            if (e?.Action == "NavigateToPosting") navigationRaised = true;
        };

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        TestAssert.WithContext("an empty reversal id must not raise a navigation", () => Assert.False(navigationRaised));
    }

    /// <summary>
    /// With the real <see cref="FinanceManager.Web.Services.ConfirmationService"/> and a user profile whose
    /// <c>ShowConfirmations</c> option is disabled, no dialog is raised and the reversal executes immediately.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest()
    {
        // Arrange
        var (vm, apiMock, confirmations) = CreateVmWithRealConfirmationService();
        apiMock.Setup(a => a.UserSettings_GetProfileAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(new FinanceManager.Shared.Dtos.Users.UserProfileSettingsDto { ShowConfirmations = false });
        var postingId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalResultDto(
                   ReversedPostingIds: new[] { postingId },
                   CreatedReversalIds: new[] { reversalId },
                   StatementDraftId: Guid.NewGuid()));

        var showCount = 0;
        confirmations.OnShow += (_, _) =>
        {
            showCount++;
            confirmations.SetResult(false);
        };

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        TestAssert.WithContext("disabled confirmations must not raise a dialog", () => Assert.Equal(0, showCount));
        Assert.Null(confirmations.CurrentRequest);
        apiMock.Verify(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Overlapping ribbon callback executions must not overwrite each other's pending confirmation:
    /// the second execution ends immediately without a second confirmation or API call while the first
    /// execution still waits for the user's decision.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_OverlappingRibbonCallbacks_WithConfirmation_CreatesSingleConfirmationAndBothComplete()
    {
        // Arrange
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        var confirmationGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstConfirmationStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmationCalls = 0;
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                if (Interlocked.Increment(ref confirmationCalls) == 1)
                {
                    firstConfirmationStarted.TrySetResult(true);
                }
                return confirmationGate.Task;
            });
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ReversalResultDto(
                   ReversedPostingIds: new[] { postingId },
                   CreatedReversalIds: new[] { reversalId },
                   StatementDraftId: Guid.NewGuid()));

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);

        Task? first = null;
        Task? second = null;
        try
        {
            // Act
            first = reverseAction!.Callback!();
            await firstConfirmationStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            second = reverseAction.Callback!();

            var secondCompleted = await Task.WhenAny(second, Task.Delay(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken)) == second;

            // Assert the overlapping state before releasing the first confirmation
            TestAssert.WithContext("the overlapping callback must terminate instead of queueing a second confirmation", () => Assert.True(secondCompleted));
            Assert.Equal(1, Volatile.Read(ref confirmationCalls));
            apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

            confirmationGate.SetResult(true);
            await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Once);
            apiMock.Verify(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            confirmationGate.TrySetResult(true);
            if (first != null && second != null)
            {
                await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            }
        }
    }

    /// <summary>
    /// With disabled confirmations overlapping ribbon callbacks must still not enter the mutating API path twice;
    /// the duplicate callback terminates while the first reversal is in flight.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_OverlappingRibbonCallbacks_WhenConfirmationsDisabled_CallsReverseApiOnceAndBothComplete()
    {
        // Arrange
        var (vm, apiMock, _) = CreateVmWithRealConfirmationService();
        apiMock.Setup(a => a.UserSettings_GetProfileAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(new FinanceManager.Shared.Dtos.Users.UserProfileSettingsDto { ShowConfirmations = false });
        var postingId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        var reversalGate = new TaskCompletionSource<ReversalResultDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstReverseStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reverseCalls = 0;
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .Returns(() =>
               {
                   if (Interlocked.Increment(ref reverseCalls) == 1)
                   {
                       firstReverseStarted.TrySetResult(true);
                   }
                   return reversalGate.Task;
               });

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);

        Task? first = null;
        Task? second = null;
        try
        {
            // Act
            first = reverseAction!.Callback!();
            await firstReverseStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            second = reverseAction.Callback!();

            var secondCompleted = await Task.WhenAny(second, Task.Delay(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken)) == second;

            // Assert the overlapping state before releasing the first API call
            TestAssert.WithContext("the overlapping callback must terminate instead of entering the reversal API path", () => Assert.True(secondCompleted));
            Assert.Equal(1, Volatile.Read(ref reverseCalls));

            reversalGate.SetResult(new ReversalResultDto(
                ReversedPostingIds: new[] { postingId },
                CreatedReversalIds: new[] { reversalId },
                StatementDraftId: Guid.NewGuid()));
            await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            apiMock.Verify(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            reversalGate.TrySetResult(new ReversalResultDto(
                ReversedPostingIds: new[] { postingId },
                CreatedReversalIds: new[] { reversalId },
                StatementDraftId: Guid.NewGuid()));
            if (first != null && second != null)
            {
                await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            }
        }
    }

    /// <summary>
    /// Without a loaded posting the guard keeps the action inert: neither the confirmation service nor
    /// the reversal API is invoked.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);

        // Act – no loading: Posting stays null
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The posting card's action register must order its groups per the project grouping convention:
    /// navigation first, the entity action group ("Reverse") next, and the linked-entities group
    /// as the last tab across all returned registers.
    /// </summary>
    [Fact]
    public void GetRibbonRegisters_GroupOrder_PlacesLinkedLast_WithOpenStatementDraft()
    {
        // Arrange
        var (vm, _) = CreateVm();

        // Act
        var registers = vm.GetRibbonRegisters(new DummyLocalizer());

        // Assert
        Assert.NotNull(registers);
        var actionsRegister = registers!.Single(r => r.Kind == UiRibbonRegisterKind.Actions);
        Assert.Equal(new[] { "Ribbon_Group_Navigation", "Ribbon_Group_Actions", "Ribbon_Group_Linked" }, actionsRegister.Tabs!.Select(t => t.Title));

        var allTabs = registers!.SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>()).ToList();
        Assert.Equal("Ribbon_Group_Linked", allTabs[^1].Title);

        // the additional linked action lives inside the linked group and does not disturb the order
        var linkedTab = actionsRegister.Tabs!.Single(t => t.Title == "Ribbon_Group_Linked");
        Assert.Contains(linkedTab.Items ?? Enumerable.Empty<UiRibbonAction>(), a => a.Id == "OpenStatementDraft");
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Click-time validation (reproducing regression tests of the "ineffective action"
    // usability finding — written before the fix and initially red)
    // ──────────────────────────────────────────────────────────────────────────

    private async Task<(PostingsCardViewModel vm, Mock<IApiClient> apiMock, Mock<FinanceManager.Web.Services.IConfirmationService> confirmations)> ArrangeNotReversibleAsync(
        ReversalValidationDto validationResult)
    {
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(validationResult);

        await vm.InitializeAsync(postingId);
        return (vm, apiMock, confirmations);
    }

    /// <summary>
    /// Reproducing regression test of the usability finding "ineffective action": when the click-time
    /// validation rejects the reversal, no confirmation is requested, the reverse API is never called,
    /// no navigation happens and the card shows the understandable localized feedback of the
    /// kind-specific (or generic) resource key — never the raw server error text. A <c>null</c> kind
    /// represents the unclassified case (empty <c>ErrorKinds</c>); the value 999 represents a future
    /// unknown server classification. Both must degrade to the generic key.
    /// </summary>
    /// <param name="kind">The server-side validation error kind, or <c>null</c> for an unclassified result.</param>
    /// <param name="expectedKey">The resource key expected for the localized card feedback.</param>
    [Theory]
    [InlineData(ReversalValidationErrorKind.AlreadyReversed, "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData(ReversalValidationErrorKind.IsReversal, "Error_ReverseNotPossible_IsReversal")]
    [InlineData(ReversalValidationErrorKind.PartiallyReversedGroup, "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData(ReversalValidationErrorKind.NoBankDraftSource, "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData(ReversalValidationErrorKind.NotFound, "Error_ReverseNotPossible_Generic")]
    [InlineData(ReversalValidationErrorKind.NotAuthorized, "Error_ReverseNotPossible_Generic")]
    [InlineData(ReversalValidationErrorKind.OwnerNotResolvable, "Error_ReverseNotPossible_Generic")]
    [InlineData(ReversalValidationErrorKind.InconsistentOwners, "Error_ReverseNotPossible_Generic")]
    [InlineData((ReversalValidationErrorKind)999, "Error_ReverseNotPossible_Generic")]
    [InlineData(null, "Error_ReverseNotPossible_Generic")]
    public async Task ReverseAsync_NotReversible_ShowsLocalizedFeedbackWithoutConfirmation(ReversalValidationErrorKind? kind, string expectedKey)
    {
        // Arrange
        const string rawServerText = "Err_Reversal_NoBankDraftSource: group has no bank posting";
        var kinds = kind.HasValue ? new[] { kind.Value } : Array.Empty<ReversalValidationErrorKind>();
        var validationResult = new ReversalValidationDto(false, new[] { rawServerText }) { ErrorKinds = kinds };
        var (vm, apiMock, confirmations) = await ArrangeNotReversibleAsync(validationResult);
        var navigationRaised = false;
        vm.UiActionRequested += (_, e) =>
        {
            if (e?.Action == "NavigateToPosting") navigationRaised = true;
        };

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TestAssert.WithContext("no navigation may happen for a non-reversible posting", () => Assert.False(navigationRaised));
        TestAssert.WithContext("the feedback must be the localized text of the mapped resource key", () => Assert.Equal(Resolve(expectedKey), vm.LastError));
        TestAssert.WithContext("the raw server error text must never reach the card", () => Assert.DoesNotContain(rawServerText, vm.LastError ?? string.Empty, StringComparison.Ordinal));
        TestAssert.WithContext("the localized feedback must not be the raw resource key itself", () => Assert.NotEqual(expectedKey, vm.LastError));

        // The action must be re-armed after the negative completion
        var finishedAction = FindReverseAction(vm);
        Assert.NotNull(finishedAction);
        TestAssert.WithContext("after the negative validation the action must be enabled again", () => Assert.False(finishedAction!.Disabled));
    }

    /// <summary>
    /// When the validation call returns <c>null</c> (empty success payload), the generic localized
    /// feedback is shown without dialog, reverse call or navigation, and the reentrancy guard is
    /// released afterwards.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ValidationReturnsNull_ShowsGenericLocalizedFeedback()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync((ReversalValidationDto?)null);

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TestAssert.WithContext("a null validation result maps to the generic localized feedback", () => Assert.Equal(Resolve("Error_ReverseNotPossible_Generic"), vm.LastError));

        // The guard is released: a second click starts a new validation instead of staying inert
        apiMock.Verify(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()), Times.Once);
        var secondAction = FindReverseAction(vm);
        Assert.NotNull(secondAction);
        Assert.False(secondAction!.Disabled);
    }

    /// <summary>
    /// Real failure mode of the existing client: the validation endpoint answers with a non-success
    /// status (or the transport fails), so <c>Postings_ValidateReversalAsync</c> throws a
    /// <see cref="HttpRequestException"/>. The card shows the generic localized feedback without any
    /// exception or server raw text, no dialog is opened, no reverse call happens and the ribbon
    /// action is enabled again afterwards.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ValidationThrowsHttpRequestException_ShowsGenericLocalizedFeedback()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error).", null, System.Net.HttpStatusCode.InternalServerError));

        var navigationRaised = false;
        vm.UiActionRequested += (_, e) =>
        {
            if (e?.Action == "NavigateToPosting") navigationRaised = true;
        };

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TestAssert.WithContext("no navigation may happen when the validation call fails", () => Assert.False(navigationRaised));
        TestAssert.WithContext("the failed validation call maps to the generic localized feedback", () => Assert.Equal(Resolve("Error_ReverseNotPossible_Generic"), vm.LastError));
        TestAssert.WithContext("no exception or server raw text reaches the card", () => Assert.DoesNotContain("500", vm.LastError ?? string.Empty, StringComparison.Ordinal));

        var finishedAction = FindReverseAction(vm);
        Assert.NotNull(finishedAction);
        TestAssert.WithContext("after the failed validation the action must be enabled again", () => Assert.False(finishedAction!.Disabled));
    }

    /// <summary>
    /// The specialized <see cref="ApiAuthenticationRequiredException"/> must not be swallowed into the
    /// generic card feedback: it is rethrown out of the ribbon callback so the existing login redirect
    /// mechanism keeps working. Neither a dialog nor a reverse call follows.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ValidationThrowsAuthenticationRequiredException_RethrowsWithoutFeedback()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .ThrowsAsync(new ApiAuthenticationRequiredException(System.Net.HttpStatusCode.Unauthorized, "Err_Auth", "authentication required"));

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await Assert.ThrowsAsync<ApiAuthenticationRequiredException>(() => reverseAction!.Callback!());

        // Assert
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Postings_ReverseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TestAssert.WithContext("the authentication exception must not degrade into a card error", () => Assert.Null(vm.LastError));
    }

    /// <summary>
    /// Direct test of the "validation pending" window: while the first validation is still in flight
    /// the ribbon action is disabled with the in-progress tooltip; a second callback ends immediately
    /// without a second validation, dialog or reverse call. After the negative completion the feedback
    /// is visible, the guard is released, the action is enabled again and a new click may start a new
    /// validation.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_PendingValidation_BlocksRetriggerAndReenablesAfterNegativeCompletion()
    {
        // Arrange
        var confirmations = CreateConfirmedConfirmationMock();
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);

        var validationGate = new TaskCompletionSource<ReversalValidationDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstValidationStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validationCalls = 0;
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .Returns(() =>
               {
                   if (Interlocked.Increment(ref validationCalls) == 1)
                   {
                       firstValidationStarted.TrySetResult(true);
                       return validationGate.Task;
                   }
                   return Task.FromResult<ReversalValidationDto?>(new ReversalValidationDto(false, new[] { "raw" })
                   {
                       ErrorKinds = new[] { ReversalValidationErrorKind.AlreadyReversed }
                   });
               });

        await vm.InitializeAsync(postingId);
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);

        // Act – start the first (gated) validation
        var first = reverseAction!.Callback!();
        await firstValidationStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert the pending window: the action is disabled with the in-progress tooltip
        var pendingAction = FindReverseAction(vm);
        Assert.NotNull(pendingAction);
        TestAssert.WithContext("the action must be disabled while the validation is pending", () => Assert.True(pendingAction!.Disabled));
        TestAssert.WithContext("the pending window reuses the in-progress tooltip", () => Assert.Equal("Ribbon_Reverse_Tooltip_InProgress", pendingAction!.Tooltip));

        // A second click ends immediately without a second validation
        var second = reverseAction.Callback!();
        var secondCompleted = await Task.WhenAny(second, Task.Delay(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken)) == second;
        TestAssert.WithContext("the retriggered callback must terminate while the validation is pending", () => Assert.True(secondCompleted));
        TestAssert.WithContext("the retrigger must not start a second validation", () => Assert.Equal(1, Volatile.Read(ref validationCalls)));
        confirmations.Verify(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);

        // Complete the first validation negatively
        validationGate.SetResult(new ReversalValidationDto(false, new[] { "raw" })
        {
            ErrorKinds = new[] { ReversalValidationErrorKind.IsReversal }
        });
        await first.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        TestAssert.WithContext("the negative completion shows the kind-specific localized feedback", () => Assert.Equal(Resolve("Error_ReverseNotPossible_IsReversal"), vm.LastError));
        var finishedAction = FindReverseAction(vm);
        Assert.NotNull(finishedAction);
        TestAssert.WithContext("after the negative completion the action must be enabled again", () => Assert.False(finishedAction!.Disabled));

        // A new click may start a new validation
        await finishedAction.Callback!();
        TestAssert.WithContext("after the release a new click starts a new validation", () => Assert.Equal(2, Volatile.Read(ref validationCalls)));
    }

    /// <summary>
    /// Positive validation: the confirmation path stays unchanged — validation runs first, then the
    /// central confirmation with the existing keys/severity, then exactly one reverse API call.
    /// </summary>
    [Fact]
    public async Task ReverseAsync_ValidValidation_RequestsConfirmationBeforeReverse()
    {
        // Arrange
        var callOrder = new List<string>();
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                lock (callOrder) { callOrder.Add("confirm"); }
                return true;
            });
        var (vm, apiMock) = CreateVm(confirmations);
        var postingId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var postingDto = BuildPostingDto(id: postingId);
        apiMock.Setup(a => a.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(postingDto);
        apiMock.Setup(a => a.Postings_ValidateReversalAsync(postingId, It.IsAny<CancellationToken>()))
               .Returns(() =>
               {
                   lock (callOrder) { callOrder.Add("validate"); }
                   return Task.FromResult<ReversalValidationDto?>(new ReversalValidationDto(true, Array.Empty<string>()));
               });
        apiMock.Setup(a => a.Postings_ReverseAsync(postingId, It.IsAny<CancellationToken>()))
               .Returns(() =>
               {
                   lock (callOrder) { callOrder.Add("reverse"); }
                   return Task.FromResult<ReversalResultDto?>(new ReversalResultDto(
                       ReversedPostingIds: new[] { postingId },
                       CreatedReversalIds: new[] { reversalId },
                       StatementDraftId: Guid.NewGuid()));
               });

        await vm.InitializeAsync(postingId);

        // Act
        var reverseAction = FindReverseAction(vm);
        Assert.NotNull(reverseAction);
        await reverseAction!.Callback!();

        // Assert
        TestAssert.WithContext("the validation must run before the confirmation and the reverse call", () =>
            Assert.Equal(new[] { "validate", "confirm", "reverse" }, callOrder));
        confirmations.Verify(c => c.ConfirmAsync(
            It.Is<FinanceManager.Web.Services.ConfirmationRequest>(r =>
                r.TitleResourceKey == "Confirmation_ReversePosting_Title"
                && r.MessageResourceKey == "Confirmation_ReversePosting_Message"
                && r.Severity == FinanceManager.Web.Services.ConfirmationSeverity.Warning),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
