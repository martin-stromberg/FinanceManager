using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.Services;

/// <summary>
/// Resolves server-provided validation message keys for display, including pipe-separated
/// formatting parameters and the server-side split-context marker.
/// </summary>
internal static class ValidationMessageDisplay
{
    private const string ServerSplitPrefix = "[Split] ";
    private const string SplitValidationKeyPrefix = "Validation_SPLIT_";

    /// <summary>
    /// Resolves a validation message through the Pages resources. A leading server-side
    /// <c>[Split] </c> marker is removed before resource lookup and rendered as a localized,
    /// human-readable context prefix instead.
    /// </summary>
    /// <param name="localizer">Localizer used for resource lookup.</param>
    /// <param name="message">Server message or resource key, optionally with pipe-separated parameters.</param>
    /// <returns>The localized display text, or the stripped server text when no resource exists.</returns>
    public static string Localize(IStringLocalizer? localizer, string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var unresolved = message;
        var hasExplicitSplitMarker = unresolved.StartsWith(ServerSplitPrefix, StringComparison.Ordinal);
        if (hasExplicitSplitMarker)
        {
            unresolved = unresolved[ServerSplitPrefix.Length..];
        }

        var keyCandidate = unresolved.Split('|')[0];
        var hasSplitContext = hasExplicitSplitMarker || keyCandidate.StartsWith(SplitValidationKeyPrefix, StringComparison.Ordinal);
        var localized = ResolveMessage(localizer, unresolved);
        if (!hasSplitContext)
        {
            return localized;
        }

        if (localizer != null)
        {
            var prefix = localizer["Validation_SplitPrefix"];
            if (!prefix.ResourceNotFound && !string.IsNullOrWhiteSpace(prefix.Value))
            {
                return $"{prefix.Value}: {localized}";
            }
        }
        return localized;
    }

    private static string ResolveMessage(IStringLocalizer? localizer, string message)
    {
        if (localizer == null)
        {
            return message;
        }

        // Check if the message contains a translation key with parameters (format: Key|param1|param2)
        if (message.Contains('|'))
        {
            var parts = message.Split('|');
            var key = parts[0];
            var parameters = parts.Skip(1).ToArray();

            // Try to get the localized string
            var localizedString = localizer[key];
            if (!localizedString.ResourceNotFound)
            {
                // Format the message with parameters
                try
                {
                    // Convert parameters to appropriate types for formatting
                    var formattedParams = new List<object>();
                    foreach (var parameter in parameters)
                    {
                        // Try to parse as DateTime for date formatting
                        if (DateTime.TryParse(parameter, out var dateValue))
                        {
                            formattedParams.Add(dateValue);
                        }
                        else
                        {
                            formattedParams.Add(parameter);
                        }
                    }

                    return string.Format(localizedString.Value, formattedParams.ToArray());
                }
                catch (FormatException)
                {
                    // If formatting fails, return the key as fallback
                    return message;
                }
            }
        }
        else
        {
            // Simple translation key without parameters
            var localizedString = localizer[message];
            if (!localizedString.ResourceNotFound)
            {
                return localizedString.Value;
            }
        }

        // If direct translation didn't work, try the old normalization approach
        var normalized = NormalizeMessage(message);
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            var normalizedKey = $"Validation_Message_{normalized}";
            var normalizedString = localizer[normalizedKey];
            if (!normalizedString.ResourceNotFound && !string.IsNullOrWhiteSpace(normalizedString.Value))
            {
                return normalizedString.Value;
            }
        }

        // Fallback to the original server-provided message
        return message;
    }

    private static string NormalizeMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var partsWords = message.Split(new[] { ' ', '\t', '\r', '\n', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(partsWords.Select(word => char.ToUpperInvariant(word[0]) + (word.Length > 1 ? word[1..] : string.Empty)));
    }
}
