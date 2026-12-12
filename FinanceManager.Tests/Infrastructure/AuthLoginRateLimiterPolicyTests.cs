using System.Net;
using System.Threading.RateLimiting;
using FinanceManager.Web.Controllers;
using FinanceManager.Web.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Unit coverage for partition selection and configuration validation of <see cref="AuthLoginRateLimiterPolicy"/>.
/// </summary>
public sealed class AuthLoginRateLimiterPolicyTests
{
    /// <summary>A configured remote IP address becomes the exact rate-limit partition key.</summary>
    [Fact]
    public void GetPartition_UsesRemoteIpAddress()
    {
        var policy = CreatePolicy();
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");

        var partition = policy.GetPartition(context);

        Assert.Equal("192.0.2.10", partition.PartitionKey);
    }

    /// <summary>A missing remote IP address uses the shared non-user-specific fallback partition.</summary>
    [Fact]
    public void GetPartition_UsesUnknown_WhenRemoteIpMissing()
    {
        var policy = CreatePolicy();
        var context = new DefaultHttpContext();

        var partition = policy.GetPartition(context);

        Assert.Equal("unknown", partition.PartitionKey);
    }

    /// <summary>Invalid permit limits fail fast with the affected configuration key.</summary>
    /// <param name="configuredValue">The invalid configured value.</param>
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("not-a-number")]
    public void Constructor_RejectsInvalidPermitLimit(string configuredValue)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CreatePolicy(new Dictionary<string, string?>
        {
            ["RateLimiting:AuthLogin:PermitLimit"] = configuredValue
        }));

        Assert.Contains("RateLimiting:AuthLogin:PermitLimit", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>Invalid window sizes fail fast with the affected configuration key.</summary>
    /// <param name="configuredValue">The invalid configured value.</param>
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("not-a-number")]
    public void Constructor_RejectsInvalidWindowSeconds(string configuredValue)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => CreatePolicy(new Dictionary<string, string?>
        {
            ["RateLimiting:AuthLogin:WindowSeconds"] = configuredValue
        }));

        Assert.Contains("RateLimiting:AuthLogin:WindowSeconds", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>A limiter created without configuration permits exactly the documented default of 30 concurrent window acquisitions.</summary>
    [Fact]
    public void GetPartition_UsesDocumentedDefaultPermitLimit_WhenConfigurationMissing()
    {
        var policy = CreatePolicy();
        var partition = policy.GetPartition(new DefaultHttpContext());
        using var limiter = partition.Factory(partition.PartitionKey);
        var leases = Enumerable.Range(0, 30)
            .Select(_ => limiter.AttemptAcquire())
            .ToArray();

        try
        {
            using var additionalLease = limiter.AttemptAcquire();

            Assert.All(leases, lease => Assert.True(lease.IsAcquired));
            Assert.False(additionalLease.IsAcquired);
        }
        finally
        {
            foreach (var lease in leases)
            {
                lease.Dispose();
            }
        }
    }

    private static AuthLoginRateLimiterPolicy CreatePolicy(IDictionary<string, string?>? values = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values ?? new Dictionary<string, string?>())
            .Build();
        return new AuthLoginRateLimiterPolicy(configuration, Mock.Of<IStringLocalizer<Controller>>());
    }
}
