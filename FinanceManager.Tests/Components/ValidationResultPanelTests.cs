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
}
