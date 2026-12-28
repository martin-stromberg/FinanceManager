using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.Infrastructure.Accounts;

/// <summary>
/// Covers the internal <see cref="AccountBalanceDeltaApplier"/> helper: netting of multiple deltas per
/// account with exactly one balance adjustment, complete skipping of net-zero accounts, and fail-closed
/// behavior when a netted non-zero account cannot be loaded from the context.
/// </summary>
public sealed class AccountBalanceDeltaApplierTests
{
    private static AppDbContext CreateSqliteContext()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static async Task<Account> CreateAccountAsync(AppDbContext db, Guid ownerUserId, string name)
    {
        var ct = TestContext.Current.CancellationToken;
        var contact = new Contact(ownerUserId, "Bank-" + name, ContactType.Bank, null);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(ct);
        var account = new Account(ownerUserId, AccountType.Giro, name, null, contact.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        return account;
    }

    /// <summary>
    /// Applies several deltas for the same account in one call and verifies the balance reflects the netted
    /// sum exactly once - i.e. the deltas are netted per account before a single adjustment is applied.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_ShouldAdjustBalanceOnce_WhenMultipleDeltasTargetSameAccount()
    {
        using var db = CreateSqliteContext();
        var ct = TestContext.Current.CancellationToken;
        var account = await CreateAccountAsync(db, Guid.NewGuid(), "A1");

        await AccountBalanceDeltaApplier.ApplyAsync(db, new[]
        {
            new AccountBalanceDelta(account.Id, 100m),
            new AccountBalanceDelta(account.Id, -30m),
            new AccountBalanceDelta(account.Id, 10m)
        }, ct);
        await db.SaveChangesAsync(ct);

        var reloaded = await db.Accounts.AsNoTracking().SingleAsync(a => a.Id == account.Id, ct);
        Assert.Equal(80m, reloaded.CurrentBalance);
    }

    /// <summary>
    /// Applies deltas that net to zero for an account that does not exist in the database and verifies the
    /// account is fully skipped: no exception is thrown because net-zero accounts are never loaded.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_ShouldSkipMissingAccountRequirement_WhenNetDeltaIsZero()
    {
        using var db = CreateSqliteContext();
        var ct = TestContext.Current.CancellationToken;
        var missingAccountId = Guid.NewGuid();

        await AccountBalanceDeltaApplier.ApplyAsync(db, new[]
        {
            new AccountBalanceDelta(missingAccountId, 50m),
            new AccountBalanceDelta(missingAccountId, -50m)
        }, ct);

        Assert.Empty(db.Accounts.Local);
    }

    /// <summary>
    /// Applies a non-zero delta for a missing account together with a valid delta for an existing account
    /// and verifies a fail-closed exception is thrown before any other account's balance is adjusted.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_ShouldThrowWithoutAdjustingOtherAccounts_WhenAccountIsMissing()
    {
        using var db = CreateSqliteContext();
        var ct = TestContext.Current.CancellationToken;
        var existing = await CreateAccountAsync(db, Guid.NewGuid(), "A1");
        var missingAccountId = Guid.NewGuid();

        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => AccountBalanceDeltaApplier.ApplyAsync(db, new[]
        {
            new AccountBalanceDelta(existing.Id, 25m),
            new AccountBalanceDelta(missingAccountId, 10m)
        }, ct));

        var reloaded = await db.Accounts.AsNoTracking().SingleAsync(a => a.Id == existing.Id, ct);
        Assert.Equal(0m, reloaded.CurrentBalance);
    }
}
