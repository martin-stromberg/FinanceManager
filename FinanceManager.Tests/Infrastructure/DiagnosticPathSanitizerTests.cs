using FinanceManager.Web.Infrastructure;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Unit tests for <see cref="DiagnosticPathSanitizer"/> (review-code finding 2 of issue #680):
/// diagnostic path classes must never leak user/entity identifiers - GUID and numeric segments
/// are masked while static route segments survive.
/// </summary>
public sealed class DiagnosticPathSanitizerTests
{
    /// <summary>Verifies that a user GUID in an admin route is masked.</summary>
    [Fact]
    public void Sanitize_AdminUserGuid_Masked()
    {
        var result = DiagnosticPathSanitizer.Sanitize("/api/admin/users/3f4a2c1e-9b8d-4e5f-a6c7-1234567890ab");

        Assert.Equal("/api/admin/users/{guid}", result);
        Assert.DoesNotContain("3f4a2c1e", result, StringComparison.Ordinal);
    }

    /// <summary>Verifies that a purely numeric segment is masked as an id.</summary>
    [Fact]
    public void Sanitize_NumericSegment_Masked()
    {
        Assert.Equal("/api/securities/{id}/prices", DiagnosticPathSanitizer.Sanitize("/api/securities/12345/prices"));
    }

    /// <summary>Verifies that static segments are preserved unchanged.</summary>
    [Fact]
    public void Sanitize_StaticSegments_Preserved()
    {
        Assert.Equal("/api/home-kpis", DiagnosticPathSanitizer.Sanitize("/api/home-kpis"));
    }

    /// <summary>Verifies that a GUID-formatted segment without hyphens is also masked.</summary>
    [Fact]
    public void Sanitize_HyphenlessGuid_Masked()
    {
        Assert.Equal("/api/admin/users/{guid}", DiagnosticPathSanitizer.Sanitize("/api/admin/users/3f4a2c1e9b8d4e5fa6c71234567890ab"));
    }

    /// <summary>Verifies that segments merely containing digits are not masked.</summary>
    [Fact]
    public void Sanitize_AlphanumericSegment_NotMasked()
    {
        Assert.Equal("/api/attachments/id/download", DiagnosticPathSanitizer.Sanitize("/api/attachments/id/download"));
    }

    /// <summary>Verifies null and empty input handling.</summary>
    [Fact]
    public void Sanitize_NullOrEmpty_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, DiagnosticPathSanitizer.Sanitize(null));
        Assert.Equal(string.Empty, DiagnosticPathSanitizer.Sanitize(string.Empty));
    }

    /// <summary>Verifies that the root path survives unchanged.</summary>
    [Fact]
    public void Sanitize_RootPath_Preserved()
    {
        Assert.Equal("/", DiagnosticPathSanitizer.Sanitize("/"));
    }

    /// <summary>
    /// Verifies the iteration-2 review fix: an IBAN in the productive linked-ibans DELETE route is
    /// masked - the IBAN is sensitive bank-account data and must never leak into diagnostic output.
    /// </summary>
    [Fact]
    public void Sanitize_LinkedIbanRoute_Masked()
    {
        var result = DiagnosticPathSanitizer.Sanitize("/api/accounts/3f4a2c1e-9b8d-4e5f-a6c7-1234567890ab/linked-ibans/DE89370400440532013000");

        Assert.Equal("/api/accounts/{guid}/linked-ibans/{iban}", result);
        Assert.DoesNotContain("DE89370400440532013000", result, StringComparison.Ordinal);
    }

    /// <summary>Verifies that the segment after linked-ibans is masked even when it is not a formally valid IBAN (route-aware defense in depth).</summary>
    [Fact]
    public void Sanitize_LinkedIbanRoutePartialValue_Masked()
    {
        var result = DiagnosticPathSanitizer.Sanitize("/api/accounts/3f4a2c1e-9b8d-4e5f-a6c7-1234567890ab/linked-ibans/partial");

        Assert.Equal("/api/accounts/{guid}/linked-ibans/{iban}", result);
        Assert.DoesNotContain("partial", result, StringComparison.Ordinal);
    }

    /// <summary>Verifies that an IBAN-shaped segment anywhere in the path is masked by format detection.</summary>
    [Fact]
    public void Sanitize_IbanShapedSegment_Masked()
    {
        var result = DiagnosticPathSanitizer.Sanitize("/api/some/DE89370400440532013000/path");

        Assert.Equal("/api/some/{iban}/path", result);
        Assert.DoesNotContain("DE89370400440532013000", result, StringComparison.Ordinal);
    }

    /// <summary>Verifies that lowercase IBAN input is masked as well (callers may not normalize case).</summary>
    [Fact]
    public void Sanitize_LowercaseIban_Masked()
    {
        var result = DiagnosticPathSanitizer.Sanitize("/api/some/de89370400440532013000/path");

        Assert.Equal("/api/some/{iban}/path", result);
    }

    /// <summary>Verifies that short alphanumeric static segments are not mistaken for IBANs.</summary>
    [Fact]
    public void Sanitize_StaticAlphanumericSegments_Preserved()
    {
        Assert.Equal("/api/home-kpis", DiagnosticPathSanitizer.Sanitize("/api/home-kpis"));
        Assert.Equal("/api/background-tasks/active", DiagnosticPathSanitizer.Sanitize("/api/background-tasks/active"));
        Assert.Equal("/api/accounts/linked-ibans", DiagnosticPathSanitizer.Sanitize("/api/accounts/linked-ibans"));
    }

    /// <summary>Verifies that a too-short IBAN-like value outside the linked-ibans route is not masked (no false positive on ordinary identifiers).</summary>
    [Fact]
    public void Sanitize_TooShortIbanShape_NotMasked()
    {
        // 2 letters + 2 digits + only 6 alphanumerics - shorter than the minimum IBAN length of 15.
        Assert.Equal("/api/x/de12345678", DiagnosticPathSanitizer.Sanitize("/api/x/de12345678"));
    }
}
