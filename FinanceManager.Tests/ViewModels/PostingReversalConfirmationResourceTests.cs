using FinanceManager.Web.Services;
using Microsoft.Extensions.Localization;
using System.Globalization;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Pins the resource contract of the posting reversal confirmation dialog: both
/// <c>Confirmation_ReversePosting_*</c> keys must resolve to non-empty localized texts for the
/// shipped cultures de and en — a missing key would degrade the modal dialog to raw technical names.
/// Each culture/key combination is an independent theory case so a single missing or mistranslated
/// resource fails exactly one case instead of masking all following combinations.
/// </summary>
public sealed class PostingReversalConfirmationResourceTests
{
    private static IStringLocalizer Localizer() => new PagesStringLocalizer();

    private static void WithCulture(string culture, Action<IStringLocalizer> check)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            check(Localizer());
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>The reversal confirmation key exists and carries a real translation in the given culture.</summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The resource key expected to exist.</param>
    [Theory]
    [InlineData("de", "Confirmation_ReversePosting_Title")]
    [InlineData("de", "Confirmation_ReversePosting_Message")]
    [InlineData("de-DE", "Confirmation_ReversePosting_Title")]
    [InlineData("de-DE", "Confirmation_ReversePosting_Message")]
    [InlineData("en", "Confirmation_ReversePosting_Title")]
    [InlineData("en", "Confirmation_ReversePosting_Message")]
    [InlineData("en-US", "Confirmation_ReversePosting_Title")]
    [InlineData("en-US", "Confirmation_ReversePosting_Message")]
    public void ReversePostingConfirmationResources_Exist(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var entry = l[key];
            Assert.False(entry.ResourceNotFound, $"[{culture}] missing {key}");
            Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"[{culture}] empty {key}");
            Assert.NotEqual(key, entry.Value);
        });
    }

    /// <summary>
    /// The German message text is jargon-free and carries the statement-draft hint in plain language:
    /// it mentions the open "Kontoauszug" with the discard/reassign usage and points the way via the
    /// "Kontoauszug" button; it does not use jargon like "kontiert", "Gegenbuchungen" or
    /// "Buchungsgruppe" anymore.
    /// </summary>
    [Fact]
    public void ReversePostingConfirmationResources_ContainStatementDraftHint_De()
    {
        WithCulture("de", l =>
        {
            var message = l["Confirmation_ReversePosting_Message"].Value;
            Assert.Contains("Kontoauszug", message, StringComparison.Ordinal);
            Assert.Contains("verwerfen", message, StringComparison.Ordinal);
            Assert.Contains("neu zuordnen", message, StringComparison.Ordinal);
            Assert.Contains("Schaltfläche", message, StringComparison.Ordinal);
            Assert.DoesNotContain("kontiert", message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Gegenbuchungen", message, StringComparison.Ordinal);
            Assert.DoesNotContain("Buchungsgruppe", message, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// The English message text is jargon-free and carries the statement-draft hint in plain language:
    /// it mentions the "statement draft" with the discard/reassign usage and the "Statement draft"
    /// button; it does not use jargon like "posting group" anymore.
    /// </summary>
    [Fact]
    public void ReversePostingConfirmationResources_ContainStatementDraftHint_En()
    {
        WithCulture("en", l =>
        {
            var message = l["Confirmation_ReversePosting_Message"].Value;
            Assert.Contains("statement draft", message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("discard", message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("reassign", message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("button", message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"Statement draft\"", message, StringComparison.Ordinal);
            Assert.DoesNotContain("posting group", message, StringComparison.OrdinalIgnoreCase);
        });
    }

    /// <summary>The linked statement-draft ribbon label exists and carries a real translation in the given culture.</summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public void ReversePostingRibbonResources_Exist(string culture)
    {
        WithCulture(culture, l =>
        {
            var entry = l["Ribbon_OpenStatementDraft"];
            Assert.False(entry.ResourceNotFound, $"[{culture}] missing Ribbon_OpenStatementDraft");
            Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"[{culture}] empty Ribbon_OpenStatementDraft");
            Assert.NotEqual("Ribbon_OpenStatementDraft", entry.Value);
        });
    }

    /// <summary>
    /// The transient Reverse ribbon tooltip keys exist and carry real translations in the given
    /// culture — the temporarily deactivated Reverse action relies on them to explain the transient
    /// disabled states (loading, validation/reversal in progress), so a missing key would degrade
    /// the tooltip to the raw technical name.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The transient tooltip resource key expected to exist.</param>
    [Theory]
    [InlineData("de", "Ribbon_Reverse_Tooltip_Loading")]
    [InlineData("de", "Ribbon_Reverse_Tooltip_InProgress")]
    [InlineData("en", "Ribbon_Reverse_Tooltip_Loading")]
    [InlineData("en", "Ribbon_Reverse_Tooltip_InProgress")]
    public void ReverseTooltipResources_Exist(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var entry = l[key];
            Assert.False(entry.ResourceNotFound, $"[{culture}] missing {key}");
            Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"[{culture}] empty {key}");
            Assert.NotEqual(key, entry.Value);
        });
    }

    /// <summary>
    /// The click-time validation feedback keys exist and carry real translations in the given culture —
    /// the non-reversible click relies on them for the understandable immediate feedback, so a missing
    /// key would degrade the card to the raw technical name.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The validation-feedback resource key expected to exist.</param>
    [Theory]
    [InlineData("de", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("de", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("de", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("de", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("de", "Error_ReverseNotPossible_Generic")]
    [InlineData("en", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("en", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("en", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("en", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("en", "Error_ReverseNotPossible_Generic")]
    public void ReverseNotPossibleResources_Exist(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var entry = l[key];
            Assert.False(entry.ResourceNotFound, $"[{culture}] missing {key}");
            Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"[{culture}] empty {key}");
            Assert.NotEqual(key, entry.Value);
        });
    }

    /// <summary>
    /// Pins the understandability of the validation feedback texts: plain language without bookkeeping
    /// jargon — no "Buchungsgruppe"/"posting group", no "Gegenbuchungen" and no technical error codes.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The validation-feedback resource key checked for jargon.</param>
    [Theory]
    [InlineData("de", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("de", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("de", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("de", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("de", "Error_ReverseNotPossible_Generic")]
    [InlineData("en", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("en", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("en", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("en", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("en", "Error_ReverseNotPossible_Generic")]
    public void ReverseNotPossibleResources_AreJargonFree(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var value = l[key].Value;
            Assert.DoesNotContain("Buchungsgruppe", value, StringComparison.Ordinal);
            Assert.DoesNotContain("Gegenbuchungen", value, StringComparison.Ordinal);
            Assert.DoesNotContain("posting group", value, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Err_", value, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Pins the layman-understandable formulation of the no-bank-draft feedback: the reason must be
    /// explained through the missing bank account in plain language and must not use the technical
    /// jargon terms "Abrechnungsgrundlage"/"settlement basis", which a non-technical user cannot
    /// relate to her securities posting.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="requiredPlainPhrase">The plain-language phrase that must be present.</param>
    /// <param name="forbiddenJargon">The technical jargon phrase that must be absent.</param>
    [Theory]
    [InlineData("de", "kein Bankkonto", "Abrechnungsgrundlage")]
    [InlineData("en", "bank account", "settlement basis")]
    public void ReverseNotPossibleNoBankDraftSource_IsLaymanUnderstandable(string culture, string requiredPlainPhrase, string forbiddenJargon)
    {
        WithCulture(culture, l =>
        {
            var value = l["Error_ReverseNotPossible_NoBankDraftSource"].Value;
            Assert.Contains(requiredPlainPhrase, value, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(forbiddenJargon, value, StringComparison.OrdinalIgnoreCase);
        });
    }

    /// <summary>
    /// No validation feedback text may use the technical jargon terms "Abrechnungsgrundlage" or
    /// "settlement basis" — they are internal bookkeeping concepts without meaning for end users.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The validation-feedback resource key checked for settlement jargon.</param>
    [Theory]
    [InlineData("de", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("de", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("de", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("de", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("de", "Error_ReverseNotPossible_Generic")]
    [InlineData("en", "Error_ReverseNotPossible_AlreadyReversed")]
    [InlineData("en", "Error_ReverseNotPossible_IsReversal")]
    [InlineData("en", "Error_ReverseNotPossible_PartiallyReversedGroup")]
    [InlineData("en", "Error_ReverseNotPossible_NoBankDraftSource")]
    [InlineData("en", "Error_ReverseNotPossible_Generic")]
    public void ReverseNotPossibleResources_ContainNoSettlementJargon(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var value = l[key].Value;
            Assert.DoesNotContain("Abrechnungsgrundlage", value, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("settlement basis", value, StringComparison.OrdinalIgnoreCase);
        });
    }

    /// <summary>
    /// The removed permanent-state tooltip keys must not exist anymore: their content moved into the
    /// click-time validation feedback keys, and leftover dead resources would mislead future readers.
    /// </summary>
    /// <param name="culture">The UI culture in which the resource is resolved.</param>
    /// <param name="key">The removed tooltip resource key that must stay absent.</param>
    [Theory]
    [InlineData("de", "Ribbon_Reverse_Tooltip_AlreadyReversed")]
    [InlineData("de", "Ribbon_Reverse_Tooltip_IsReversal")]
    [InlineData("en", "Ribbon_Reverse_Tooltip_AlreadyReversed")]
    [InlineData("en", "Ribbon_Reverse_Tooltip_IsReversal")]
    public void RemovedReverseTooltipResources_DoNotExist(string culture, string key)
    {
        WithCulture(culture, l =>
        {
            var entry = l[key];
            Assert.True(entry.ResourceNotFound, $"[{culture}] dead key {key} still exists");
        });
    }
}
