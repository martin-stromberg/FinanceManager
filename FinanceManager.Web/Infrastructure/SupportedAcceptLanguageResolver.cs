using System.Globalization;
using FinanceManager.Web.Services.Help;

namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Resolves the best supported UI language from an HTTP Accept-Language header value.
/// </summary>
internal static class SupportedAcceptLanguageResolver
{
    /// <summary>
    /// Resolves the highest-quality supported language, including parent-language fallbacks.
    /// </summary>
    /// <param name="acceptLanguage">The raw Accept-Language header value.</param>
    /// <returns>The supported language code, or the configured default language.</returns>
    public static string Resolve(string? acceptLanguage)
    {
        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            var acceptedLanguages = acceptLanguage
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select((entry, index) => ParseAcceptedLanguage(entry, index))
                .Where(entry => entry is not null)
                .OrderByDescending(entry => entry!.Value.Quality)
                .ThenBy(entry => entry!.Value.Index)
                .Select(entry => entry!.Value.Language);

            foreach (var language in acceptedLanguages)
            {
                var match = FindSupportedLanguage(language);
                if (match is not null)
                {
                    return match;
                }
            }
        }

        return HelpLanguages.DefaultLanguage;
    }

    private static (string Language, double Quality, int Index)? ParseAcceptedLanguage(string entry, int index)
    {
        var parts = entry.Split(';', StringSplitOptions.TrimEntries);
        var language = parts[0];
        if (language.Length == 0 || language == "*")
        {
            return null;
        }

        var quality = 1.0;
        if (parts.Length > 1)
        {
            var qualityPart = parts.FirstOrDefault(part => part.StartsWith("q=", StringComparison.OrdinalIgnoreCase));
            if (qualityPart is not null
                && (!double.TryParse(qualityPart[2..], NumberStyles.Number, CultureInfo.InvariantCulture, out quality)
                    || quality <= 0
                    || quality > 1))
            {
                return null;
            }
        }

        return (language, quality, index);
    }

    private static string? FindSupportedLanguage(string language)
    {
        var candidate = language.Trim();
        while (candidate.Length > 0)
        {
            var match = HelpLanguages.Supported.FirstOrDefault(supported => string.Equals(supported, candidate, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }

            var separatorIndex = candidate.LastIndexOf('-');
            if (separatorIndex < 0)
            {
                break;
            }

            candidate = candidate[..separatorIndex];
        }

        return null;
    }
}
