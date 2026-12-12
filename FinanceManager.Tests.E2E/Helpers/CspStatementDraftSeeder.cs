using System.Globalization;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Seeds statement drafts for CSP browser flows through the API surface or directly through the
/// database when a persisted export fixture is required.
/// </summary>
public sealed class CspStatementDraftSeeder
{
    private readonly string _databasePath;

    /// <summary>Creates a statement-draft seeder for the E2E SQLite database.</summary>
    /// <param name="databasePath">Path to the SQLite database backing the E2E server.</param>
    public CspStatementDraftSeeder(string databasePath)
    {
        _databasePath = databasePath;
    }

    /// <summary>
    /// Creates a preliminary statement draft with three persisted rows through the real API surface,
    /// following the seeding pattern of the quick-edit value-takeover tests: one account, one
    /// preliminary draft (which starts with a single entry), then a batch update that fills the
    /// existing row and creates two additional rows.
    /// </summary>
    /// <param name="page">Authenticated page whose cookies authorize the API calls.</param>
    /// <param name="scenario">Unique scenario prefix used for account naming.</param>
    /// <returns>The created draft including its entries.</returns>
    public async Task<StatementDraftDto> CreateQuickEditDraftAsync(IPage page, string scenario)
    {
        var account = await new AccountsApiSeedHelper(page).CreateAccountAsync(
            $"CSP {scenario} {Guid.NewGuid():N}",
            CspIbanFactory.CreateUnique());

        var draft = await BrowserApiHelper.PostJsonAsync<CreatePreliminaryStatementDraftRequest, StatementDraftDto>(
            page,
            "/api/statement-drafts/preliminary",
            new CreatePreliminaryStatementDraftRequest(account.Id));

        var entryId = draft.Entries!.Single().Id;
        await BrowserApiHelper.PostJsonAsync(page, $"/api/statement-drafts/{draft.DraftId}/entries/batch-update", new
        {
            updates = new[]
            {
                new
                {
                    entryId,
                    fields = new Dictionary<string, object?>
                    {
                        ["BookingDate"] = DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        ["ValutaDate"] = null,
                        ["Amount"] = 10m,
                        ["Subject"] = "CSP Source Subject",
                        ["RecipientName"] = "CSP Source Recipient",
                        ["BookingDescription"] = "CSP Source Description"
                    }
                }
            },
            creates = new[]
            {
                new
                {
                    clientId = Guid.NewGuid(),
                    bookingDate = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    valutaDate = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    amount = 20m,
                    subject = "CSP Middle Subject",
                    bookingDescription = "CSP Middle Description",
                    recipientName = "CSP Middle Recipient"
                },
                new
                {
                    clientId = Guid.NewGuid(),
                    bookingDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    valutaDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    amount = 30m,
                    subject = "CSP Next Subject",
                    bookingDescription = "CSP Next Description",
                    recipientName = "CSP Next Recipient"
                }
            },
            deletes = Array.Empty<Guid>()
        });

        return draft;
    }

    /// <summary>
    /// Seeds a plain statement draft with two entries directly through the database, ready for the
    /// ribbon export actions.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <returns>The identifier of the created draft.</returns>
    public async Task<Guid> SeedExportDraftAsync(Guid userId)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;
        await using var db = new AppDbContext(options);

        var draft = new StatementDraft(userId, "csp-export.csv", null, "CSP Export");
        draft.AddEntry(new DateTime(2026, 1, 5), -42.5m, "CSP Alpha Export", "Shop A", new DateTime(2026, 1, 6), "EUR", null, false);
        draft.AddEntry(new DateTime(2026, 1, 10), 17m, "CSP Beta Export", null, null, null, null, false);
        db.StatementDrafts.Add(draft);
        db.StatementDraftEntries.AddRange(draft.Entries);
        await db.SaveChangesAsync();
        return draft.Id;
    }
}
