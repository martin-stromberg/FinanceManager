using System.Globalization;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Creates IBAN values for CSP end-to-end test accounts.
/// </summary>
public static class CspIbanFactory
{
    /// <summary>
    /// Builds a unique valid-looking German IBAN for test accounts.
    /// </summary>
    /// <returns>A unique IBAN string.</returns>
    public static string CreateUnique()
    {
        var value = unchecked((uint)Guid.NewGuid().GetHashCode()) % 100000000;
        return string.Create(CultureInfo.InvariantCulture, $"DE507005000000{value:00000000}");
    }
}
