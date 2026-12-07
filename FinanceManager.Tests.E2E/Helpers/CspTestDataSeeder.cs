using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Seeds a compact, representative data set for the CSP browser-matrix tests: account data with
/// postings plus one security with price history. The data gives the home, report and list pages
/// enough real content to exercise their regular render paths.
/// </summary>
public sealed class CspTestDataSeeder
{
    private readonly string _databasePath;

    /// <summary>Creates a seeder for the E2E SQLite database.</summary>
    /// <param name="databasePath">Path to the SQLite database backing the E2E server.</param>
    public CspTestDataSeeder(string databasePath)
    {
        _databasePath = databasePath;
    }

    /// <summary>
    /// Seeds representative account, posting and security data for the given owner.
    /// </summary>
    /// <param name="page">Authenticated page used by account seeding helpers.</param>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <returns>A task completing when all data is persisted.</returns>
    public async Task SeedRepresentativeDataAsync(IPage page, Guid ownerUserId)
    {
        var accountHelper = new AccountsApiSeedHelper(page, _databasePath, ownerUserId);
        var bankContactId = await accountHelper.CreateBankContactAsync($"CSP Bank {Guid.NewGuid():N}");
        var account = await accountHelper.CreateAccountWithBalanceAsync(
            $"CSP Giro {Guid.NewGuid():N}",
            "DE02120300000000202051",
            FinanceManager.Shared.Dtos.Accounts.AccountType.Giro,
            2_500m,
            "CSP Bank",
            new[]
            {
                new AccountsApiSeedHelper.SeededPosting(DateTime.UtcNow.Date.AddDays(-3), 1_200m, bankContactId),
                new AccountsApiSeedHelper.SeededPosting(DateTime.UtcNow.Date.AddDays(-2), -125.50m, bankContactId)
            },
            bankContactId);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;
        await using var db = new AppDbContext(options);

        var security = new Security(
            ownerUserId,
            "CSP Test ETF",
            $"CSP{Guid.NewGuid():N}"[..8].ToUpperInvariant(),
            null,
            null,
            "EUR",
            null);
        db.Securities.Add(security);
        db.SecurityPrices.Add(new SecurityPrice(security.Id, DateTime.UtcNow.Date.AddDays(-10), 100m));
        db.SecurityPrices.Add(new SecurityPrice(security.Id, DateTime.UtcNow.Date, 110m));
        db.Postings.Add(new Posting(
            Guid.NewGuid(),
            PostingKind.Security,
            account.AccountId,
            null,
            null,
            security.Id,
            DateTime.UtcNow.Date.AddDays(-8),
            -1_000m,
            null,
            null,
            null,
            SecurityPostingSubType.Buy,
            10m));
        await db.SaveChangesAsync();
    }
}
