namespace FinanceManager.Tests.E2E;

/// <summary>
/// xUnit collection for the production-like CSP reexecution tests. It is separate from the regular
/// Playwright collection because the server must run with Production environment configuration.
/// Parallelization is disabled because both collections seed and restore the same shared source-tree
/// file <c>FinanceManager.Web/release-metadata.json</c> (see
/// <see cref="PlaywrightWebAppFixture"/>); concurrent fixture initialization would corrupt the
/// captured original content or leave test metadata behind.
/// </summary>
[CollectionDefinition(CollectionName, DisableParallelization = true)]
public sealed class CspProductionCollection : ICollectionFixture<CspProductionWebAppFixture>
{
    /// <summary>Name of the production CSP xUnit collection.</summary>
    public const string CollectionName = "PlaywrightProductionCsp";
}
