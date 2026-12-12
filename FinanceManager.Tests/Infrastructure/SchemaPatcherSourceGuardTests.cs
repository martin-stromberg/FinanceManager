using System.Reflection;
using FinanceManager.Infrastructure.Setup;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Guard tests that pin the post-migration contract of <see cref="SchemaPatcher"/>:
/// schema evolution is exclusively owned by EF Core migrations, so the runtime patcher must not
/// contain schema-changing SQL (no ALTER TABLE / CREATE INDEX / CREATE TABLE / DROP). Its remaining
/// responsibilities are the backup file migration and the aggregate rebuild enqueue.
/// </summary>
public sealed class SchemaPatcherSourceGuardTests
{
    /// <summary>
    /// The historical <c>EnsureAspNetUsersColumnsAsync</c> runtime schema patch must stay removed.
    /// </summary>
    [Fact]
    public void SchemaPatcher_HasNoSchemaPatchMethod()
    {
        var methods = typeof(SchemaPatcher)
            .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Select(m => m.Name);

        Assert.DoesNotContain(methods, name => name.Contains("EnsureAspNetUsers", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The public entry point must stay stable for the web startup integration.
    /// </summary>
    [Fact]
    public void SchemaPatcher_PublicEntryPointExists()
    {
        var method = typeof(SchemaPatcher).GetMethod(
            "RunPostMigrationPatches",
            BindingFlags.Static | BindingFlags.Public,
            null,
            new[] { typeof(IServiceProvider), typeof(FinanceManager.Infrastructure.AppDbContext), typeof(Microsoft.Extensions.Logging.ILogger) },
            null);

        Assert.NotNull(method);
    }

    /// <summary>
    /// The SchemaPatcher source must not contain schema-changing SQL statements.
    /// </summary>
    [Fact]
    public void SchemaPatcher_ContainsNoSchemaChangingSql()
    {
        var sourcePath = FindRepoFile(Path.Combine("FinanceManager.Infrastructure", "Setup", "SchemaPatcher.cs"));
        Assert.True(sourcePath != null, "SchemaPatcher.cs source file not found relative to the test assembly.");

        var source = File.ReadAllText(sourcePath!);
        foreach (var keyword in new[] { "ALTER TABLE", "CREATE INDEX", "CREATE TABLE", "DROP TABLE", "ADD COLUMN" })
        {
            Assert.DoesNotContain(keyword, source, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string? FindRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        return null;
    }
}
