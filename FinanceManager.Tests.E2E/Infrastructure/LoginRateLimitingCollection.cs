namespace FinanceManager.Tests.E2E;

/// <summary>Serializes login rate-limiting tests on their isolated host.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LoginRateLimitingCollection : ICollectionFixture<LoginRateLimitingWebAppFixture>
{
    /// <summary>Collection name.</summary>
    public const string Name = "LoginRateLimiting";
}
