using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="StatementDraftService.CreateDraftAsync"/> end to end for Sparkasse camt.052
/// ZIP archives (in-memory SQLite, file type and parser registered manually like in
/// <see cref="StatementDraftServiceTests_SparkasseMt940"/>): a single draft for the evidenced
/// three-day archive, automatic account detection via <c>Rpt/Acct/Id/IBAN</c>, the no-account
/// fallback and duplicate marking on re-import (proving the deterministic
/// <c>FI-UMSATZ-ID</c>-based subject).
/// </summary>
public sealed class StatementDraftServiceTests_SparkasseCamt
{
    private const string ThirdDaySubject = "2026-10-31-00.10.30.923086";

    private static (StatementDraftService sut, AppDbContext db, Guid ownerId) Create()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var owner = new FinanceManager.Domain.Users.User("owner", "hash", true);
        db.Users.Add(owner);
        db.SaveChanges();
        var ownerContact = new Contact(owner.Id, "Ich", ContactType.Self, null, null);
        db.Contacts.Add(ownerContact);
        db.SaveChanges();

        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddLogging();
        services.AddScoped<IStatementFileParser, Sparkasse_Camt_StatementFileParser>();
        services.AddScoped<IStatementFile, Sparkasse_Camt_StatementFile>();
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));
        var sp = services.BuildServiceProvider();

        var accountService = new StubAccountService();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), accountService, sp.GetRequiredService<IStatementFileFactory>(), sp.GetServices<IStatementFileParser>(), NullLogger<StatementDraftService>.Instance, null);
        return (sut, db, owner.Id);
    }

    /// <summary>
    /// Uploading a Sparkasse camt.052 archive whose <c>Rpt/Acct/Id/IBAN</c> matches an existing
    /// account must create a single draft with all booked movements of the three day reports,
    /// automatically assigned to that account, with all fields mapped from the XML.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateSingleDraft_WithAllMovements()
    {
        var (sut, db, owner) = Create();
        var account = new Account(owner, AccountType.Giro, "Sparkassen-Giro", CamtTestData.Iban, Guid.NewGuid());
        db.Accounts.Add(account);
        db.SaveChanges();

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "export.zip", CamtTestData.EvidenceArchive(false), CancellationToken.None))
        {
            Assert.Equal(account.Id, draft.DetectedAccountId);
            Assert.Equal(3, draft.Entries.Count);
            Assert.Contains(draft.Entries, e =>
                e.BookingDate == new DateTime(2026, 9, 1)
                && e.ValutaDate == new DateTime(2026, 9, 2)
                && e.Amount == 139.00m
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.Subject == "2026-09-01-00.04.15.622214"
                && e.RecipientName == "Stromberg, Martin"
                && e.CurrencyCode == "EUR");
            Assert.Contains(draft.Entries, e =>
                e.BookingDate == new DateTime(2026, 10, 1)
                && e.Subject == "2026-10-01-00.09.15.794691");
            Assert.Contains(draft.Entries, e =>
                e.BookingDate == new DateTime(2026, 11, 2)
                && e.Subject == ThirdDaySubject);
            counter++;
        }

        Assert.Equal(1, counter);
    }

    /// <summary>
    /// The version-8 archive maps identically - the <c>Sts/Cd</c>, <c>BICFI</c> and
    /// <c>Dbtr/Pty/Nm</c> deviations are transparent for the draft creation.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateSingleDraft_ForV8Archive()
    {
        var (sut, db, owner) = Create();
        var account = new Account(owner, AccountType.Giro, "Sparkassen-Giro", CamtTestData.Iban, Guid.NewGuid());
        db.Accounts.Add(account);
        db.SaveChanges();

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "export.zip", CamtTestData.EvidenceArchive(true), CancellationToken.None))
        {
            Assert.Equal(account.Id, draft.DetectedAccountId);
            Assert.Equal(3, draft.Entries.Count);
            Assert.Contains(draft.Entries, e =>
                e.BookingDescription == "SONSTIGE GUTSCHRIFT"
                && e.Subject == "2026-09-01-00.04.15.622214");
            counter++;
        }

        Assert.Equal(1, counter);
    }

    /// <summary>
    /// Without a matching account the draft must still be created - <c>DetectedAccountId</c> stays
    /// null so the existing assignment flow can take over; no account is created implicitly.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown()
    {
        var (sut, _, owner) = Create();
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "export.zip", zip, CancellationToken.None))
        {
            Assert.Null(draft.DetectedAccountId);
            Assert.Single(draft.Entries);
            counter++;
        }

        Assert.Equal(1, counter);
    }

    /// <summary>
    /// A re-import must be flagged as a duplicate: an existing <see cref="StatementEntry"/> with
    /// the same booking date, subject (the deterministic <c>FI-UMSATZ-ID</c> reference) and amount
    /// causes the new draft entry to be marked
    /// <see cref="StatementDraftEntryStatus.AlreadyBooked"/> instead of being booked twice.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists()
    {
        var (sut, db, owner) = Create();
        db.StatementEntries.Add(new StatementEntry(
            Guid.NewGuid(),
            new DateTime(2026, 11, 2),
            139.00m,
            ThirdDaySubject,
            Guid.NewGuid().ToString("N"),
            "Stromberg, Martin",
            new DateTime(2026, 11, 3),
            "EUR",
            "SONST.GUTSCHRIFT",
            false,
            false));
        db.SaveChanges();

        var zip = CamtTestData.CreateZip(new ZipEntrySpec("2026.11.02.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                ntries: CamtTestData.Ntry(
                    bookingDate: "2026-11-02",
                    valDt: "2026-11-03",
                    fiUmsatzRef: ThirdDaySubject)))));

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "export.zip", zip, CancellationToken.None))
        {
            var entry = Assert.Single(draft.Entries);
            Assert.Equal(StatementDraftEntryStatus.AlreadyBooked, entry.Status);
            counter++;
        }

        Assert.Equal(1, counter);
    }
}
