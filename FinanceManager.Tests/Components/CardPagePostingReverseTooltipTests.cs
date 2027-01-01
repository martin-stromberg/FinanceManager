using Bunit;
using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace FinanceManager.Tests.Components
{
    /// <summary>
    /// bUnit regression tests for the posting card's Reverse ribbon action: the permanent states
    /// (already reversed posting, reversal posting) keep the action active — the click-time validation
    /// delivers the understandable reason instead of a tooltip-only permanent blockage — and after a
    /// failed load the action must not claim the posting is still loading.
    /// </summary>
    public sealed class CardPagePostingReverseTooltipTests : BunitContext
    {
        /// <summary>
        /// Fixes the thread culture to en-US (so localized tooltip texts are deterministic across
        /// machines) and stubs the loading-bar JS interop calls the card page invokes during render.
        /// </summary>
        public CardPagePostingReverseTooltipTests()
        {
            CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            CultureInfo.CurrentUICulture = new CultureInfo("en-US");
            Services.AddScoped<LoadingBarService>();
            Services.AddSingleton<IConfirmationService>(Mock.Of<IConfirmationService>());
            JSInterop.SetupVoid("financeManager.loadingBar.start").SetVoidResult();
            JSInterop.SetupVoid("financeManager.loadingBar.stop").SetVoidResult();
        }

        private void RegisterCommonServices(Mock<IApiClient> apiMock)
        {
            Services.AddSingleton(apiMock.Object);
            Services.AddLocalization(options => options.ResourcesPath = "Resources");
            Services.AddSingleton(typeof(IStringLocalizer<Pages>), new PagesStringLocalizer());
            Services.AddSingleton<ICurrentUserService>(new TestCurrentUserService { IsAuthenticated = false });
            Services.AddSingleton<IFmCssVarsInterop, FinanceManager.Tests.TestHelpers.NoOpFmCssVarsInterop>();
        }

        private static PostingServiceDto BuildPostingDto(Guid id, bool isReversed = false, bool isReversal = false)
        {
            return new PostingServiceDto(
                Id: id,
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
                ReversedByPostingId: isReversed ? Guid.NewGuid() : null,
                ReversalForPostingId: isReversal ? Guid.NewGuid() : null);
        }

        /// <summary>
        /// For an already reversed posting the Reverse button stays active — the click-time validation
        /// delivers the understandable reason instead of a tooltip-only permanent blockage.
        /// </summary>
        [Fact]
        public void PostingCard_ReverseButton_Enabled_WhenPostingIsReversed()
        {
            // Arrange
            var apiMock = new Mock<IApiClient>();
            var id = Guid.NewGuid();
            apiMock.Setup(a => a.Postings_GetByIdAsync(id, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(BuildPostingDto(id, isReversed: true));
            RegisterCommonServices(apiMock);

            // Act
            var cut = Render<FinanceManager.Web.Components.Pages.CardPage>(parameters => parameters
                .Add(p => p.Kind, "postings")
                .Add(p => p.Id, id));

            // Assert
            cut.WaitForAssertion(() =>
            {
                var reverseBtn = cut.FindAll("button").FirstOrDefault(b => b.Id == "Reverse");
                Assert.NotNull(reverseBtn);
                Assert.False(reverseBtn!.HasAttribute("disabled"));
                var title = reverseBtn.GetAttribute("title");
                Assert.NotEqual("This posting has already been reversed.", title);
            });
        }

        /// <summary>
        /// For a reversal posting the Reverse button stays active — the click-time validation delivers
        /// the understandable reason instead of a tooltip-only permanent blockage.
        /// </summary>
        [Fact]
        public void PostingCard_ReverseButton_Enabled_WhenPostingIsReversal()
        {
            // Arrange
            var apiMock = new Mock<IApiClient>();
            var id = Guid.NewGuid();
            apiMock.Setup(a => a.Postings_GetByIdAsync(id, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(BuildPostingDto(id, isReversal: true));
            RegisterCommonServices(apiMock);

            // Act
            var cut = Render<FinanceManager.Web.Components.Pages.CardPage>(parameters => parameters
                .Add(p => p.Kind, "postings")
                .Add(p => p.Id, id));

            // Assert
            cut.WaitForAssertion(() =>
            {
                var reverseBtn = cut.FindAll("button").FirstOrDefault(b => b.Id == "Reverse");
                Assert.NotNull(reverseBtn);
                Assert.False(reverseBtn!.HasAttribute("disabled"));
                var title = reverseBtn.GetAttribute("title");
                Assert.NotEqual("Reversal postings cannot be reversed.", title);
            });
        }

        /// <summary>
        /// When loading the posting fails, nothing is loading anymore: the deactivated Reverse button
        /// must not carry the loading tooltip — no tooltip is rendered and the visible error state
        /// explains the situation.
        /// </summary>
        [Fact]
        public void PostingCard_ReverseButton_NoLoadingTooltip_WhenLoadFailed()
        {
            // Arrange
            var apiMock = new Mock<IApiClient>();
            var id = Guid.NewGuid();
            apiMock.Setup(a => a.Postings_GetByIdAsync(id, It.IsAny<CancellationToken>()))
                   .ReturnsAsync((PostingServiceDto?)null);
            apiMock.Setup(a => a.LastError).Returns("Posting not found");
            RegisterCommonServices(apiMock);

            // Act
            var cut = Render<FinanceManager.Web.Components.Pages.CardPage>(parameters => parameters
                .Add(p => p.Kind, "postings")
                .Add(p => p.Id, id));

            // Assert
            cut.WaitForAssertion(() =>
            {
                var reverseBtn = cut.FindAll("button").FirstOrDefault(b => b.Id == "Reverse");
                Assert.NotNull(reverseBtn);
                Assert.True(reverseBtn!.HasAttribute("disabled"));
                // the button title falls back to the action label when no tooltip is set — the
                // loading claim must be gone either way
                var title = reverseBtn.GetAttribute("title");
                Assert.NotEqual("The posting is still loading.", title);
            });
        }

        private sealed class TestCurrentUserService : ICurrentUserService
        {
            public Guid UserId { get; set; } = Guid.NewGuid();
            public string? PreferredLanguage { get; set; }
            public bool IsAuthenticated { get; set; }
            public bool IsAdmin { get; set; }
        }
    }
}
