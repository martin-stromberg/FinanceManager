using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="StatementDraftService.CreateDraftAsync"/> end to end for Sparkasse transaction CSV
/// uploads (in-memory SQLite, file type and parser registered manually like in
/// <see cref="StatementDraftServiceTests"/>): draft creation with all movements, automatic account
/// detection via the <c>Auftragskonto</c> IBAN, the no-account fallback, and duplicate marking against
/// already imported statement entries.
/// </summary>
public sealed class StatementDraftServiceTests_SparkasseCsv
{
    private const string Iban = "DE44500105170648489890";
    private const string Mt940Token = "MREF+E000000000001.01.20200001CRED+DE00ZZZ00000000000";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private const string Header11 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"";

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
        services.AddScoped<IStatementFileParser, Sparkasse_CSV_StatementFileParser>();
        services.AddScoped<IStatementFile, Sparkasse_Csv_StatementFile>();
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));
        var sp = services.BuildServiceProvider();

        var accountService = new StubAccountService();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), accountService, sp.GetRequiredService<IStatementFileFactory>(), sp.GetServices<IStatementFileParser>(), NullLogger<StatementDraftService>.Instance, null);
        return (sut, db, owner.Id);
    }

    private static byte[] CreateSparkasseCsvBytes(string content)
        => Encoding.UTF8.GetBytes(content);

    private static string Row17(string iban = Iban, string bookingDate = "02.11.26", string amount = "139,00")
        => $"\"{iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"Umsatz gebucht\";\"\"";

    private static string Row11(string iban = Iban, string bookingDate = "02.11.26", string amount = "139,00")
        => $"\"{iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"{Mt940Token}\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"Umsatz gebucht\"";

    private static string Csv17(params string[] rows) => Header17 + "\r\n" + string.Join("\r\n", rows) + "\r\n";
    private static string Csv11(params string[] rows) => Header11 + "\r\n" + string.Join("\r\n", rows) + "\r\n";

    /// <summary>
    /// Uploading a Sparkasse CSV whose <c>Auftragskonto</c> IBAN matches an existing account must create a
    /// draft containing every booked movement with mapped fields, automatically assigned to that account.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateEntries_AndDetectAccount_ForSparkasseCsv()
    {
        var (sut, db, owner) = Create();
        var account = new Account(owner, AccountType.Giro, "Sparkassen-Giro", Iban, Guid.NewGuid());
        db.Accounts.Add(account);
        db.SaveChanges();

        var csv = Csv17(Row17(bookingDate: "02.11.26"), Row17(bookingDate: "01.10.26"), Row17(bookingDate: "01.09.26"));
        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsatz-csv.CSV", CreateSparkasseCsvBytes(csv), CancellationToken.None))
        {
            Assert.Equal(account.Id, draft.DetectedAccountId);
            Assert.Equal(3, draft.Entries.Count);
            Assert.Contains(draft.Entries, e =>
                e.BookingDate == new DateTime(2026, 11, 2)
                && e.Amount == 139.00m
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.RecipientName == "Musterperson, Max"
                && e.CurrencyCode == "EUR");
            counter++;
        }
        Assert.Equal(1, counter);
    }

    /// <summary>
    /// Without a matching account the draft must still be created - <c>DetectedAccountId</c> stays null so
    /// the existing assignment flow can take over; no account is created implicitly.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown()
    {
        var (sut, _, owner) = Create();

        var csv = Csv17(Row17());
        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsatz-csv.CSV", CreateSparkasseCsvBytes(csv), CancellationToken.None))
        {
            Assert.Null(draft.DetectedAccountId);
            Assert.Single(draft.Entries);
            counter++;
        }
        Assert.Equal(1, counter);
    }

    /// <summary>
    /// A re-import must be flagged as a duplicate: an existing <see cref="StatementEntry"/> with the same
    /// booking date, subject (the unchanged MREF+ token of the MT940 variant) and amount causes the new
    /// draft entry to be marked <see cref="StatementDraftEntryStatus.AlreadyBooked"/> instead of being
    /// booked twice.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists()
    {
        var (sut, db, owner) = Create();
        db.StatementEntries.Add(new StatementEntry(
            Guid.NewGuid(),
            new DateTime(2026, 11, 2),
            139.00m,
            Mt940Token,
            Guid.NewGuid().ToString("N"),
            "Musterperson, Max",
            new DateTime(2026, 11, 3),
            "EUR",
            "SONST.GUTSCHRIFT",
            false,
            false));
        db.SaveChanges();

        var csv = Csv11(Row11());
        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsatz-mt940.CSV", CreateSparkasseCsvBytes(csv), CancellationToken.None))
        {
            var entry = Assert.Single(draft.Entries);
            Assert.Equal(StatementDraftEntryStatus.AlreadyBooked, entry.Status);
            counter++;
        }
        Assert.Equal(1, counter);
    }
}
