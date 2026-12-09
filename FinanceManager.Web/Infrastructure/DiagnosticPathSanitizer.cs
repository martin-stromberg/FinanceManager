using System.Text.RegularExpressions;

namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Normalizes URL paths for diagnostic logging so that identifier segments cannot leak into log
/// output (issue #680 diagnostic guardrail: no user ids/GUIDs/IBANs in diagnostic paths). Segments
/// that are GUIDs are replaced with <c>{guid}</c>, purely numeric segments with <c>{id}</c> and
/// IBANs with <c>{iban}</c> - covering e.g. <c>api/admin/users/{id}</c> and
/// <c>api/accounts/{guid}/linked-ibans/{iban}</c> - while ordinary static segments are preserved so
/// the path class remains useful for attribution.
/// </summary>
internal static partial class DiagnosticPathSanitizer
{
    // IBAN shape: 2 letters country code, 2 check digits, 11-30 alphanumeric BBAN characters
    // (total length 15-34 per ISO 13616). Case-insensitive because callers may not normalize case.
    // No static route segment of the application matches this shape; over-masking is safe because
    // the sanitizer exists purely for diagnostic attribution.
    [GeneratedRegex(@"^[a-z]{2}[0-9]{2}[a-z0-9]{11,30}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IbanRegex();

    /// <summary>
    /// Replaces identifier path segments with placeholders. Never returns sensitive values:
    /// only static route segments survive unchanged.
    /// </summary>
    /// <param name="path">The raw absolute path, or <c>null</c>.</param>
    /// <returns>The redacted path class, or an empty string for <c>null</c>/empty input.</returns>
    public static string Sanitize(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        var segments = path.Split('/');
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (segment.Length == 0)
            {
                continue;
            }

            if (Guid.TryParse(segment, out _))
            {
                segments[i] = "{guid}";
            }
            else if (IsNumeric(segment))
            {
                segments[i] = "{id}";
            }
            else if (IsIbanSegment(segments, i))
            {
                segments[i] = "{iban}";
            }
        }

        return string.Join('/', segments);
    }

    private static bool IsIbanSegment(string[] segments, int index)
    {
        var segment = segments[index];

        // Route-aware masking: the productive DELETE route
        // api/accounts/{accountId}/linked-ibans/{iban} carries an IBAN in the segment following
        // "linked-ibans" - mask it unconditionally, regardless of whether the concrete value
        // satisfies the formal IBAN shape (defense in depth for partial/nonstandard input).
        if (index > 0 && string.Equals(segments[index - 1], "linked-ibans", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IbanRegex().IsMatch(segment);
    }

    private static bool IsNumeric(string segment)
    {
        foreach (var c in segment)
        {
            if (!char.IsDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}
