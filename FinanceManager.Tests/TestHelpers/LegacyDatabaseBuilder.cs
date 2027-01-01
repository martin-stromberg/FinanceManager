using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Auth;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Builds a legacy database file at the migration state immediately before the account
/// reconciliation feature: migrated up to <see cref="TargetMigration"/>, seeded with synthetic
/// users, accounts with deliberately wrong balances and postings, and with the EF migration
/// history and lock tables removed afterwards. The result is recognized as a legacy database
/// by the recovery code because it carries user tables but no migration history.
/// <c>EnsureCreated()</c> cannot replace this builder because it would create the current schema
/// including the reconciliation tables and the seeded marker.
/// </summary>
internal static class LegacyDatabaseBuilder
{
    /// <summary>
    /// Id of the last migration before the account reconciliation feature was introduced.
    /// </summary>
    public const string TargetMigration = "20261212225705_AddStatementDraftEntryContactManual";

    /// <summary>
    /// Username of the synthetic legacy user.
    /// </summary>
    public const string LegacyUsername = "legacy.user";

    /// <summary>
    /// Password of the synthetic legacy user.
    /// </summary>
    public const string LegacyPassword = "LegacyUser1!";

    /// <summary>
    /// Result data of a built legacy database for test convenience.
    /// </summary>
    /// <param name="UserId">Id of the synthetic legacy user.</param>
    /// <param name="BankContactId">Id of the synthetic bank contact.</param>
    /// <param name="AccountId">Id of the synthetic account with the wrong balance.</param>
    /// <param name="PostingSum">Sum of the posting amounts (the correct balance).</param>
    /// <param name="WrongBalance">The deliberately wrong balance stored on the account.</param>
    /// <value>Die wichtigsten IDs und Beträge der erzeugten Legacy-Testdatenbank.</value>
    internal sealed record LegacyDatabaseContent(Guid UserId, Guid BankContactId, Guid AccountId, decimal PostingSum, decimal WrongBalance);

    /// <summary>
    /// Creates the legacy database file at the given path. The file must not exist yet.
    /// </summary>
    /// <param name="databasePath">Target file path of the legacy database.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="customizeAsync">Optional hook running after the standard legacy content has been saved and before the migration bookkeeping is removed. It can add scenario-specific users, accounts, postings and aggregate rows on the same pre-feature schema.</param>
    /// <returns>The ids and values of the seeded content.</returns>
    internal static async Task<LegacyDatabaseContent> BuildAsync(
        string databasePath,
        CancellationToken ct = default,
        Func<AppDbContext, LegacyDatabaseContent, CancellationToken, Task>? customizeAsync = null)
    {
        var connectionString = $"Data Source={databasePath};Pooling=False";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;

        Guid userId;
        Guid bankContactId;
        Guid accountId;
        const decimal wrongBalance = 999.99m;
        decimal postingSum;

        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync(TargetMigration, ct).ConfigureAwait(false);

            var user = new User(LegacyUsername, "placeholder")
            {
                Id = Guid.NewGuid(),
                NormalizedUserName = LegacyUsername.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            };
            user.SetPasswordHash(new Pbkdf2IdentityPasswordHasher().Hash(LegacyPassword));
            userId = user.Id;

            var contact = new Contact(userId, "Legacy Bank", ContactType.Bank, null);
            bankContactId = contact.Id;

            var account = new Account(userId, AccountType.Giro, "GiroLegacy", null, bankContactId);
            accountId = account.Id;

            var amounts = new[] { 100.00m, 200.00m, -49.25m };
            postingSum = amounts.Sum();
            foreach (var amount in amounts)
            {
                db.Add(new FinanceManager.Domain.Postings.Posting(
                    Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null,
                    new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc), amount));
            }

            // Deliberately wrong balance: diverges from the raw posting sum so the
            // reconciliation against this legacy database has something to correct.
            account.AdjustBalance(wrongBalance);

            db.Add(user);
            db.Add(contact);
            db.Add(account);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            if (customizeAsync is not null)
            {
                var content = new LegacyDatabaseContent(userId, bankContactId, accountId, postingSum, wrongBalance);
                await customizeAsync(db, content, ct).ConfigureAwait(false);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
        }

        // Remove the EF migration bookkeeping: a legacy database carries no migration history,
        // which is exactly how the recovery code distinguishes it from an interrupted new database.
        await using (var connection = new SqliteConnection(connectionString))
        {
            await connection.OpenAsync(ct).ConfigureAwait(false);
            await using var dropHistory = connection.CreateCommand();
            dropHistory.CommandText = "DROP TABLE IF EXISTS \"__EFMigrationsHistory\"";
            await dropHistory.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            await using var dropLock = connection.CreateCommand();
            dropLock.CommandText = "DROP TABLE IF EXISTS \"__EFMigrationsLock\"";
            await dropLock.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        return new LegacyDatabaseContent(userId, bankContactId, accountId, postingSum, wrongBalance);
    }
}
