namespace FinanceManager.Tests.Integration;

/// <summary>
/// Shared helper for generating syntactically plausible, unique IBAN-like strings for integration
/// tests. IBAN validation is not enforced by the application; uniqueness per test is the only
/// requirement, so this is not a real IBAN checksum implementation.
/// </summary>
public static class IbanTestHelper
{
    /// <summary>
    /// Generates a syntactically plausible German IBAN-like string that is unique per call.
    /// </summary>
    /// <returns>The generated IBAN-like string.</returns>
    public static string NewUniqueIban()
    {
        var digits = Math.Abs(Guid.NewGuid().GetHashCode()).ToString("D18").Substring(0, 18);
        return $"DE50{digits}";
    }
}
