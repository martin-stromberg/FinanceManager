using System.Text.RegularExpressions;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>Shared parsing helpers for exact Content-Security-Policy assertions.</summary>
internal static class CspTestHelpers
{
    /// <summary>Returns one semicolon-separated CSP directive without leading/trailing whitespace.</summary>
    /// <param name="policy">The complete CSP header value.</param>
    /// <param name="name">The directive name to find.</param>
    /// <returns>The matching directive text.</returns>
    public static string GetDirective(string policy, string name)
    {
        var directive = policy.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .SingleOrDefault(value => value.StartsWith(name + " ", StringComparison.Ordinal));
        Assert.False(string.IsNullOrWhiteSpace(directive), $"CSP directive '{name}' is missing in '{policy}'.");
        return directive!;
    }

    /// <summary>Extracts the single nonce source expression from the script-src directive.</summary>
    /// <param name="policy">The complete CSP header value.</param>
    /// <returns>The raw nonce value without the <c>'nonce-</c> prefix.</returns>
    public static string GetScriptNonce(string policy)
    {
        var directive = GetDirective(policy, "script-src");
        var match = Regex.Match(directive, @"'nonce-([^'\s]+)'");
        Assert.True(match.Success, $"CSP script directive contains no nonce: '{directive}'.");
        return match.Groups[1].Value;
    }

    /// <summary>Extracts nonce attributes of all importmap script elements in raw HTML.</summary>
    /// <param name="html">The raw response HTML.</param>
    /// <returns>The nonce attribute values in document order.</returns>
    public static IReadOnlyList<string> GetImportMapNonces(string html)
    {
        return Regex.Matches(html, @"<script\b(?=[^>]*\btype\s*=\s*[""']importmap[""'])(?<attrs>[^>]*)>", RegexOptions.IgnoreCase | RegexOptions.Singleline)
            .Select(match =>
            {
                var nonce = Regex.Match(match.Value, @"\bnonce\s*=\s*[""'](?<nonce>[^""']+)[""']", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                return nonce.Success ? nonce.Groups["nonce"].Value : string.Empty;
            })
            .ToArray();
    }
}
