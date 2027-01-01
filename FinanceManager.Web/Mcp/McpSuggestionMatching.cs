using System.Text.RegularExpressions;

namespace FinanceManager.Web.Mcp;

/// <summary>
/// Read-only replicas of the security- and savings-plan matching normalizations of the
/// statement-draft classification (<c>StatementDraftService.Classification.cs</c>) for the
/// EP-04 suggestion tools. Contact matching is no longer replicated here — it lives in the
/// central pure <c>FinanceManager.Domain.Contacts.ContactMatcher</c> shared by pipeline,
/// API and MCP. The pipeline methods mutate and persist draft entries; these helpers
/// evaluate the same heuristics against already materialized DTO data without any write
/// effect (core invariant of EP-04: suggestions never persist user data).
/// </summary>
internal static class McpSuggestionMatching
{
    /// <summary>
    /// Normalizes German umlauts to ASCII-friendly replacements ("ä"→"ae", "ß"→"ss"),
    /// identical to the pipeline normalization.
    /// </summary>
    /// <param name="text">Input text (may be null/empty).</param>
    /// <returns>The normalized string (never null).</returns>
    public static string NormalizeUmlauts(string? text)
    {
        if (string.IsNullOrEmpty(text)) { return string.Empty; }
        return text
            .Replace("ä", "ae", StringComparison.OrdinalIgnoreCase)
            .Replace("ö", "oe", StringComparison.OrdinalIgnoreCase)
            .Replace("ü", "ue", StringComparison.OrdinalIgnoreCase)
            .Replace("ß", "ss", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Normalizes text for security matching (umlauts, upper-case, A–Z/0–9 only) —
    /// identical to the pipeline's <c>NormalizeForSecurityMatch</c>.
    /// </summary>
    /// <param name="text">Raw text.</param>
    /// <returns>The normalized probe string.</returns>
    public static string NormalizeForSecurityMatch(string? text)
    {
        var baseText = NormalizeUmlauts(text ?? string.Empty).ToUpperInvariant();
        return Regex.Replace(baseText, "[^A-Z0-9]", string.Empty, RegexOptions.CultureInvariant);
    }

    /// <summary>
    /// Collapses all whitespace — the savings-plan subject normalization of the pipeline.
    /// </summary>
    /// <param name="text">Raw text.</param>
    /// <returns>The whitespace-free string.</returns>
    public static string RemoveWhitespace(string? text)
        => Regex.Replace(text ?? string.Empty, "\\s+", string.Empty);
}
