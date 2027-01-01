using Bunit;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Tests for the <see cref="ValidationResultPanel"/> component, which renders draft-validation
/// messages and turns a message's related-record reference into a navigable card link - but only
/// for general (non-entry-specific) messages, since entry-specific hints are shown inline next to
/// the entry itself rather than as a standalone linkable card.
/// </summary>
public sealed class ValidationResultPanelTests : BunitContext
{
    /// <summary>
    /// Ensures that a general validation message with related-record metadata renders a card link.
    /// </summary>
    [Fact]
    public void GeneralMessage_WithRelatedRecord_RendersCardLink()
    {
        // Arrange
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new PagesStringLocalizer());

        var draftId = Guid.NewGuid();
        var relatedId = Guid.NewGuid();
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"http://localhost/card/statement-drafts/{draftId}");

        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("SAVINGSPLAN_DUE", "Information", "Validation_SAVINGSPLAN_DUE|Test Plan|05/01/2025", draftId, null, "savings-plans", relatedId)
            });

        // Act
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(ValidationResultPanel));
            builder.AddAttribute(1, nameof(ValidationResultPanel.ValidationResult), result);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        // Assert
        var links = cut.FindAll("a");
        Assert.Single(links);
        var expectedBack = Uri.EscapeDataString($"card/statement-drafts/{draftId}");
        Assert.Equal($"card/savings-plans/{relatedId}?back={expectedBack}", links[0].GetAttribute("href"));
        Assert.Contains("validation-result-related-link", links[0].ClassList);
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Ensures that entry-specific messages are not treated as general hints in the panel.
    /// </summary>
    [Fact]
    public void EntrySpecificMessage_WithRelatedRecord_DoesNotRenderCardLink()
    {
        // Arrange
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new PagesStringLocalizer());

        var draftId = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var relatedId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_HINT", "Information", "Validation_ENTRY_NO_CONTACT", draftId, entryId, "savings-plans", relatedId)
            });

        // Act
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(ValidationResultPanel));
            builder.AddAttribute(1, nameof(ValidationResultPanel.ValidationResult), result);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        // Assert
        Assert.Empty(cut.FindAll("a"));
    }

    private (Guid accountId, string escapedBack, IRenderedComponent<Bunit.Rendering.ContainerFragment> cut) ArrangePreliminaryPanel(string pipeTarget, bool omitPipe = false)
    {
        // The localizer resolves against CurrentUICulture; pin it to en-US so the warning-text
        // assertions are stable regardless of the developer machine's OS culture. The previous
        // culture is restored right after the synchronous render so the test does not leak its
        // culture override into other tests running on the same thread.
        var previousCulture = System.Globalization.CultureInfo.CurrentUICulture;
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new PagesStringLocalizer());

        var draftId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"http://localhost/card/statement-drafts/{draftId}");

        var message = omitPipe
            ? "Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED"
            : $"Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED|{string.Format(pipeTarget, accountId)}";
        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("PRELIMINARY_POSTINGS_WILL_BE_REVERSED", "Warning", message, draftId, null, "accounts", accountId)
            });

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(ValidationResultPanel));
            builder.AddAttribute(1, nameof(ValidationResultPanel.ValidationResult), result);
            builder.CloseComponent();
        };

        IRenderedComponent<Bunit.Rendering.ContainerFragment> cut;
        try
        {
            cut = Render(fragment);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previousCulture;
        }
        return (accountId, Uri.EscapeDataString($"card/statement-drafts/{draftId}"), cut);
    }

    /// <summary>
    /// The new application-relative pipe payload must render a single posting-list link whose href is
    /// relative (no leading slash) so the browser resolves it against the dynamic
    /// <c>&lt;base href&gt;</c> under reverse-proxy subfolder hosting (issue #702).
    /// </summary>
    [Fact]
    public void PreliminaryWarning_WithRelativePayload_RendersPostingListLink()
    {
        var (accountId, escapedBack, cut) = ArrangePreliminaryPanel("list/postings/account/{0}");

        var links = cut.FindAll("a.validation-result-related-link");
        Assert.Single(links);
        var href = links[0].GetAttribute("href");
        Assert.DoesNotMatch("^/", href!);
        Assert.Equal($"list/postings/account/{accountId}?back={escapedBack}", href);
    }

    /// <summary>
    /// The legacy root-absolute payload (<c>/list/postings/account/{id}</c>) produced before the fix
    /// must be normalized to exactly the same relative href as the new format.
    /// </summary>
    [Fact]
    public void PreliminaryWarning_WithLegacyRootAbsolutePayload_RendersRelativePostingListLink()
    {
        var (accountId, escapedBack, cut) = ArrangePreliminaryPanel("/list/postings/account/{0}");

        var links = cut.FindAll("a.validation-result-related-link");
        Assert.Single(links);
        var href = links[0].GetAttribute("href");
        Assert.DoesNotMatch("^/", href!);
        Assert.Equal($"list/postings/account/{accountId}?back={escapedBack}", href);
    }

    /// <summary>
    /// A target that already carries query parameters must keep them; the <c>back</c> parameter is
    /// appended with <c>&amp;</c> instead of producing a second question mark.
    /// </summary>
    [Fact]
    public void PreliminaryWarning_WithExistingQuery_AppendsBackWithAmpersand()
    {
        var (accountId, escapedBack, cut) = ArrangePreliminaryPanel("list/postings/account/{0}?x=1");

        var link = Assert.Single(cut.FindAll("a.validation-result-related-link"));
        var href = link.GetAttribute("href")!;
        Assert.Equal($"list/postings/account/{accountId}?x=1&back={escapedBack}", href);
    }

    /// <summary>
    /// A target with query and fragment must keep both: <c>back</c> is appended before the fragment
    /// and the fragment stays fully intact.
    /// </summary>
    [Fact]
    public void PreliminaryWarning_WithQueryAndFragment_AppendsBackBeforeFragment_AndPreservesFragment()
    {
        var (accountId, escapedBack, cut) = ArrangePreliminaryPanel("list/postings/account/{0}?x=1#details");

        var link = Assert.Single(cut.FindAll("a.validation-result-related-link"));
        var href = link.GetAttribute("href")!;
        Assert.Equal($"list/postings/account/{accountId}?x=1&back={escapedBack}#details", href);
    }

    /// <summary>
    /// External absolute URLs, protocol-relative URLs and internal paths outside the posting-list
    /// route must not render any link at all - in particular no fallback to the generic
    /// <c>card/accounts/{id}</c> card link, even though the message carries valid RelatedRecord
    /// metadata exactly like the real infrastructure payload.
    /// </summary>
    /// <param name="pipeTarget">Malformed or external pipe target used for the negative case.</param>
    [Theory]
    [InlineData("https://evil.example/list/postings/account/{0}")]
    [InlineData("//evil.example/list/postings/account/{0}")]
    [InlineData("list/postings/security/{0}")]
    [InlineData("card/accounts/{0}")]
    [InlineData("list/postings/account/not-a-guid")]
    [InlineData("")]
    public void PreliminaryWarning_WithExternalOrMalformedPayload_DoesNotRenderLink(string pipeTarget)
    {
        var (_, _, cut) = ArrangePreliminaryPanel(pipeTarget);

        Assert.Empty(cut.FindAll("a.validation-result-related-link"));
        Assert.DoesNotContain("card/accounts/", cut.Markup, StringComparison.Ordinal);
        // The localized warning hint itself must stay visible even when no link is rendered.
        Assert.Contains("[Warning]", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Preliminary postings", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// A malformed payload consisting of exactly the message key without any pipe segment must
    /// render no link at all - in particular it must not fall through to the generic related-record
    /// branch and produce the <c>card/accounts/{id}</c> card link, even though the message carries
    /// valid RelatedRecord metadata exactly like the real infrastructure payload.
    /// </summary>
    [Fact]
    public void PreliminaryWarning_WithoutPipeSegment_DoesNotRenderLink()
    {
        var (_, _, cut) = ArrangePreliminaryPanel(string.Empty, omitPipe: true);

        Assert.Empty(cut.FindAll("a.validation-result-related-link"));
        Assert.DoesNotContain("card/accounts/", cut.Markup, StringComparison.Ordinal);
        // The localized warning hint itself must stay visible even when no link is rendered.
        Assert.Contains("[Warning]", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Preliminary postings", cut.Markup, StringComparison.Ordinal);
    }
    private IRenderedComponent<ValidationResultPanel> RenderPanelInEnglish(
        DraftValidationResultDto result,
        bool allowProceed = false,
        bool showEntryMessages = false,
        Action<object>? embeddedOnFinished = null,
        Action? embeddedClose = null,
        string? currentPath = null)
        => RenderPanelInCulture("en-US", result, allowProceed, showEntryMessages, embeddedOnFinished, embeddedClose, currentPath);

    private IRenderedComponent<ValidationResultPanel> RenderPanelInCulture(
        string cultureName,
        DraftValidationResultDto result,
        bool allowProceed = false,
        bool showEntryMessages = false,
        Action<object>? embeddedOnFinished = null,
        Action? embeddedClose = null,
        string? currentPath = null)
    {
        var previousCulture = System.Globalization.CultureInfo.CurrentUICulture;
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new CulturePagesStringLocalizer(cultureName));
        if (!string.IsNullOrWhiteSpace(currentPath))
        {
            Services.GetRequiredService<NavigationManager>().NavigateTo($"http://localhost/{currentPath}");
        }

        try
        {
            return Render<ValidationResultPanel>(parameters =>
            {
                parameters.Add(component => component.ValidationResult, result);
                parameters.Add(component => component.AllowProceed, allowProceed);
                parameters.Add(component => component.ShowEntryMessages, showEntryMessages);
                if (embeddedOnFinished != null)
                {
                    parameters.AddCascadingValue("EmbeddedOnFinished", embeddedOnFinished);
                }
                if (embeddedClose != null)
                {
                    parameters.AddCascadingValue("EmbeddedClose", embeddedClose);
                }
            });
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    /// <summary>
    /// Entry-scoped messages become visible when the panel is explicitly used in entry context.
    /// </summary>
    [Fact]
    public void Render_ShouldShowEntryMessage_WhenEntryContextEnabled()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", draftId, entryId)
            });

        // Act
        var cut = RenderPanelInEnglish(result, showEntryMessages: true);

        // Assert
        Assert.Contains("No contact assigned.", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// A validation containing a non-bypassable error must not offer the proceed action.
    /// </summary>
    [Fact]
    public void Render_ShouldHideProceed_WhenErrorExists()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", draftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result, allowProceed: true, showEntryMessages: true);

        // Assert
        Assert.Empty(cut.FindAll(".validation-result-actions .btn-primary"));
        Assert.Single(cut.FindAll(".validation-result-actions .btn-secondary"));
    }

    /// <summary>
    /// A warning-only validation keeps the proceed action available for the confirmed force-warnings retry.
    /// </summary>
    [Fact]
    public void Render_ShouldShowProceed_WhenOnlyWarningExists()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("SAVINGSPLAN_MISSING_FOR_SELF", "Warning", "Validation_SAVINGSPLAN_MISSING_FOR_SELF", draftId, Guid.NewGuid())
            });

        object? finishedPayload = null;
        var closed = false;

        // Act
        var cut = RenderPanelInEnglish(
            result,
            allowProceed: true,
            showEntryMessages: true,
            embeddedOnFinished: payload => finishedPayload = payload,
            embeddedClose: () => closed = true);
        cut.Find(".validation-result-actions .btn-primary").Click();

        // Assert
        Assert.NotNull(finishedPayload);
        Assert.Equal(true, finishedPayload!.GetType().GetProperty("Confirm")?.GetValue(finishedPayload));
        Assert.True(closed);
    }

    /// <summary>
    /// A successful validation without messages renders an explicit localized no-issues feedback.
    /// </summary>
    [Fact]
    public void Render_ShouldShowNoIssues_WhenValidationHasNoMessages()
    {
        // Arrange
        var result = new DraftValidationResultDto(Guid.NewGuid(), true, Array.Empty<DraftValidationMessageDto>());

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        var empty = Assert.Single(cut.FindAll(".validation-result-empty"));
        Assert.Contains("No issues found.", empty.TextContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Entry-only validation feedback explains where the hidden entry hints are shown and keeps an explicit close action available.
    /// </summary>
    [Fact]
    public void Render_ShouldShowEntryHintAndClose_WhenOnlyEntrySpecificMessagesExist()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", draftId, Guid.NewGuid())
            });
        var closed = false;

        // Act
        var cut = RenderPanelInEnglish(result, embeddedClose: () => closed = true);
        var hint = cut.Find(".validation-result-entry-hint");
        cut.Find(".validation-result-actions .btn-secondary").Click();

        // Assert
        Assert.Contains("The validation hints are shown at the marked entries in the list.", hint.TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".validation-result-list"));
        Assert.Empty(cut.FindAll(".validation-result-actions .btn-primary"));
        Assert.True(closed);
    }

    /// <summary>
    /// Entry-specific messages anchored to a different draft cannot be marked in the currently displayed
    /// entry list. They are rendered directly in the panel instead of producing a misleading list hint.
    /// </summary>
    [Fact]
    public void Render_ShouldShowForeignDraftEntryMessageDirectly_WhenEntryContextHidden()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var childDraftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", childDraftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        var item = Assert.Single(cut.FindAll(".validation-result-list li"));
        Assert.Contains("No contact assigned.", item.TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".validation-result-entry-hint"));
    }

    /// <summary>
    /// A foreign-draft message without explicit related-record metadata still links to the affected
    /// statement-draft card so the user can reach the entry context that cannot be marked in the current list.
    /// </summary>
    [Fact]
    public void Render_ShouldLinkForeignDraftMessageToStatementDraft_WhenNoRelatedRecordExists()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var childDraftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("SPLIT_AMOUNT_MISMATCH", "Error", "Validation_SPLIT_AMOUNT_MISMATCH", childDraftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result, currentPath: $"card/statement-drafts/{draftId}");

        // Assert
        var link = Assert.Single(cut.FindAll("a.validation-result-related-link"));
        var expectedBack = Uri.EscapeDataString($"card/statement-drafts/{draftId}");
        Assert.Equal($"card/statement-drafts/{childDraftId}?back={expectedBack}", link.GetAttribute("href"));
        Assert.DoesNotMatch("^/", link.GetAttribute("href")!);
    }

    /// <summary>
    /// The not-found error of a deleted draft is rendered as a localized panel message and never as an
    /// additional contradictory no-issues state.
    /// </summary>
    [Fact]
    public void Render_ShouldShowDraftNotFoundError_WithoutNoIssues()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("DRAFT_NOT_FOUND", "Error", "Validation_DRAFT_NOT_FOUND", draftId, null)
            });

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        Assert.Contains("The statement draft no longer exists.", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".validation-result-empty"));
    }

    /// <summary>
    /// An invalid result without messages must not claim that no issues were found; the invalid header
    /// remains the only state feedback until the server supplies a concrete reason.
    /// </summary>
    [Fact]
    public void Render_ShouldNotShowNoIssues_WhenInvalidResultHasNoMessages()
    {
        // Arrange
        var result = new DraftValidationResultDto(Guid.NewGuid(), false, Array.Empty<DraftValidationMessageDto>());

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        Assert.Empty(cut.FindAll(".validation-result-empty"));
    }

    /// <summary>
    /// Hidden entry-specific messages keep their explanatory hint visible even when general messages
    /// are already rendered in the panel.
    /// </summary>
    [Fact]
    public void Render_ShouldShowEntryHint_WhenGeneralAndHiddenEntryMessagesExist()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("PRELIMINARY_POSTINGS_WILL_BE_REVERSED", "Warning", "Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED", draftId, null),
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", draftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        Assert.Single(cut.FindAll(".validation-result-list li"));
        var hint = Assert.Single(cut.FindAll(".validation-result-entry-hint"));
        Assert.Contains("The validation hints are shown at the marked entries in the list.", hint.TextContent, StringComparison.Ordinal);
        Assert.Contains("Preliminary postings", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// The server-side split marker is replaced by a localized context prefix instead of leaking
    /// the technical key into the panel.
    /// </summary>
    [Fact]
    public void Render_ShouldLocalizeSplitPrefixedMessage_WhenEntryContextEnabled()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "[Split] Validation_ENTRY_NO_CONTACT", draftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result, showEntryMessages: true);

        // Assert
        Assert.Contains("Split: No contact assigned.", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("[Split]", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Validation_ENTRY_NO_CONTACT", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// The split-context prefix itself follows the active UI culture instead of remaining English.
    /// </summary>
    [Fact]
    public void Render_ShouldUseGermanSplitPrefix_WhenGermanCultureIsActive()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "[Split] Validation_ENTRY_NO_CONTACT", draftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInCulture("de-DE", result, showEntryMessages: true);

        // Assert
        Assert.Contains("Aufteilung: Kein Kontakt zugeordnet.", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Split: Kein Kontakt zugeordnet.", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// Pipe-separated formatting parameters are still evaluated after the split marker has been removed.
    /// </summary>
    [Fact]
    public void Render_ShouldFormatPipeParameters_WhenSplitPrefixedMessageHasParameters()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("SAVINGSPLAN_DUE", "Information", "[Split] Validation_SAVINGSPLAN_DUE|Test Plan|05/01/2025", draftId, Guid.NewGuid())
            });

        // Act
        var cut = RenderPanelInEnglish(result, showEntryMessages: true);

        // Assert
        Assert.Contains("Split: Savings plan 'Test Plan' is due", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("[Split] Validation_SAVINGSPLAN_DUE", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// Validation severities use the German resources instead of the raw English server values in a German UI culture.
    /// </summary>
    [Fact]
    public void Render_ShouldLocalizeSeverities_WhenGermanCultureIsActive()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_NO_CONTACT", "Error", "Validation_ENTRY_NO_CONTACT", draftId, null),
                new("PRELIMINARY_POSTINGS_WILL_BE_REVERSED", "Warning", "Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED", draftId, null)
            });

        // Act
        var cut = RenderPanelInCulture("de-DE", result);

        // Assert
        Assert.Contains("[Fehler]", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("[Warnung]", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("[Error]", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("[Warning]", cut.Markup, StringComparison.Ordinal);
    }

    /// <summary>
    /// Unknown severity values remain visible in their raw form instead of disappearing when no resource exists.
    /// </summary>
    [Fact]
    public void Render_ShouldKeepRawSeverity_WhenSeverityResourceIsUnknown()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("CUSTOM", "UnitTestOnlySeverity", "Validation_ENTRY_NEEDS_CHECK", draftId, null)
            });

        // Act
        var cut = RenderPanelInEnglish(result);

        // Assert
        Assert.Contains("[UnitTestOnlySeverity]", cut.Markup, StringComparison.Ordinal);
    }

    private sealed class CulturePagesStringLocalizer : IStringLocalizer<FinanceManager.Web.Pages>
    {
        private readonly PagesStringLocalizer _inner = new();
        private readonly System.Globalization.CultureInfo _culture;

        public CulturePagesStringLocalizer(string cultureName)
        {
            _culture = new System.Globalization.CultureInfo(cultureName);
        }

        public LocalizedString this[string name] => Lookup(() => _inner[name]);

        public LocalizedString this[string name, params object[] arguments] => Lookup(() => _inner[name, arguments]);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
            => Lookup(() => _inner.GetAllStrings(includeParentCultures).ToList());

        private T Lookup<T>(Func<T> lookup)
        {
            var previousCulture = System.Globalization.CultureInfo.CurrentUICulture;
            System.Globalization.CultureInfo.CurrentUICulture = _culture;
            try
            {
                return lookup();
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentUICulture = previousCulture;
            }
        }
    }

}
