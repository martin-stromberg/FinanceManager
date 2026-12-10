using System.Text.RegularExpressions;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Http;

namespace FinanceManager.Tests.Web.Services;

/// <summary>
/// Unit coverage for request-local creation and reuse of Content-Security-Policy nonces.
/// </summary>
public sealed class CspNonceTests
{
    /// <summary>The same HTTP context reuses exactly the same nonce, including pipeline reexecution.</summary>
    [Fact]
    public void GetOrCreate_ReturnsSameValueWithinSameHttpContext()
    {
        var context = new DefaultHttpContext();

        var first = CspNonce.GetOrCreate(context);
        var second = CspNonce.GetOrCreate(context);

        Assert.Equal(first, second);
    }

    /// <summary>Distinct HTTP contexts receive distinct nonces rather than sharing a reusable process value.</summary>
    [Fact]
    public void GetOrCreate_ReturnsDifferentValuesAcrossContexts()
    {
        var firstContext = new DefaultHttpContext();
        var secondContext = new DefaultHttpContext();

        var first = CspNonce.GetOrCreate(firstContext);
        var second = CspNonce.GetOrCreate(secondContext);

        Assert.NotEqual(first, second);
    }

    /// <summary>Generated values are Base64 encodings of sixteen cryptographically random bytes.</summary>
    [Fact]
    public void GetOrCreate_ProducesBase64OfSufficientEntropy()
    {
        var context = new DefaultHttpContext();

        var nonce = CspNonce.GetOrCreate(context);

        Assert.Matches(new Regex("^[A-Za-z0-9+/]+={0,2}$"), nonce);
        var bytes = Convert.FromBase64String(nonce);
        Assert.Equal(16, bytes.Length);
    }
}
