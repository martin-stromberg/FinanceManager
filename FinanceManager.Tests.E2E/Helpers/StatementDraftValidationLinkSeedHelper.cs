using System.Collections.Generic;
using System.Globalization;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Deterministic seeding for the statement-draft validation-link scenarios (issue #702): books a
/// preliminary statement draft through the real booking flow - only a real booked, unreversed
/// preliminary posting triggers the validation warning - and seeds the non-preliminary "real"
/// statement draft directly in the database (precedent: <c>PreliminaryStatementDraftE2ETests</c>),
/// because the upload/parser path is irrelevant for the validation-link assertions. Both hosting
/// variants (root and PathBase) use this exact same flow so their assertions stay comparable.
/// </summary>
public sealed class StatementDraftValidationLinkSeedHelper
{
    private readonly IPage _page;
    private readonly string _databasePath;
    private readonly Guid _ownerUserId;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatementDraftValidationLinkSeedHelper"/> class.
    /// </summary>
    /// <param name="page">Authenticated Playwright page whose session cookies carry the API calls.</param>
    /// <param name="databasePath">Path to the SQLite database backing the E2E server.</param>
    /// <param name="ownerUserId">Owner user id for directly seeded database rows.</param>
    public StatementDraftValidationLinkSeedHelper(IPage page, string databasePath, Guid ownerUserId)
    {
        _page = page;
        _databasePath = databasePath;
        _ownerUserId = ownerUserId;
    }

    /// <summary>Identifiers of the seeded scenario data.</summary>
    /// <param name="AccountId">Account carrying the preliminary posting and the detected real draft.</param>
    /// <param name="RealDraftId">Non-preliminary statement draft whose validation shows the warning.</param>
    /// <returns>The seeded scenario identifiers.</returns>
    public sealed record SeededScenario(Guid AccountId, Guid RealDraftId);

    /// <summary>
    /// Books a preliminary posting onto a fresh account and seeds a non-preliminary statement draft
    /// for the same account, so validating that draft produces the
    /// <c>PRELIMINARY_POSTINGS_WILL_BE_REVERSED</c> warning. All browser API calls use the documented
    /// relative <c>api/…</c> form so they resolve against the dynamic <c>&lt;base href&gt;</c> under
    /// both root and PathBase hosting.
    /// </summary>
    /// <returns>The seeded account and real-draft identifiers.</returns>
    public async Task<SeededScenario> SeedAsync()
    {
        var account = await new AccountsApiSeedHelper(_page).CreateAccountAsync("E2E Validation Link", "DE50700500000007882910");

        var contact = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            _page,
            "api/contacts",
            new ContactCreateRequest("E2E Shop", ContactType.Organization, null, null, false));

        var prelimDraft = await BrowserApiHelper.PostJsonAsync<CreatePreliminaryStatementDraftRequest, StatementDraftDto>(
            _page,
            "api/statement-drafts/preliminary",
            new CreatePreliminaryStatementDraftRequest(account.Id));

        var entryId = prelimDraft.Entries!.Single().Id;
        await BrowserApiHelper.PostJsonAsync(_page, $"api/statement-drafts/{prelimDraft.DraftId}/entries/batch-update", new
        {
            updates = new[]
            {
                new
                {
                    entryId,
                    fields = new Dictionary<string, object?>
                    {
                        ["BookingDate"] = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        ["Amount"] = 100m,
                        ["Subject"] = "Preliminary",
                        ["RecipientName"] = "E2E Shop",
                        ["BookingDescription"] = "Preliminary booking"
                    }
                }
            },
            creates = new object[] { },
            deletes = System.Array.Empty<Guid>()
        });

        await BrowserApiHelper.PostJsonAsync(_page, $"api/statement-drafts/{prelimDraft.DraftId}/entries/{entryId}/contact", new StatementDraftSetContactRequest(contact.Id));
        await BrowserApiHelper.PostNoContentAsync(_page, $"api/statement-drafts/{prelimDraft.DraftId}/book?forceWarnings=false");

        await using var db = CreateDbContext();
        var realDraft = new StatementDraft(_ownerUserId, "real-statement.csv", "", "Real statement");
        realDraft.SetDetectedAccount(account.Id);
        realDraft.AddEntry(DateTime.Today, 50m, "Real", "E2E Shop", DateTime.Today, null, null, false, false);
        db.StatementDrafts.Add(realDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return new SeededScenario(account.Id, realDraft.Id);
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;
        return new AppDbContext(options);
    }
}
