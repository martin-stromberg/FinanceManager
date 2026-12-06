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
/// Covers <see cref="StatementDraftService.CreateDraftAsync"/> end to end for Sparkasse MT940 text
/// exports (in-memory SQLite, file type and parser registered manually like in
/// <see cref="StatementDraftServiceTests_SparkasseCsv"/>): a single draft with the movements of all day
/// blocks, automatic account detection via the mod-97 derived IBAN, the no-account fallback, and
/// duplicate marking against already imported statement entries (proving the subject byte-equality
/// across the CSV and MT940 formats).
/// </summary>
public sealed class StatementDraftServiceTests_SparkasseMt940
{
    private const string AccountIdentification = "40050150/0454091869";
    private const string DerivedIban = "DE60400501500454091869";
    private const string SubjectToken = "MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566";

    private const string Tag86Evidence =
        "166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n" +
        "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n" +
        "6608?32Stromberg, Martin";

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
        services.AddScoped<IStatementFileParser, Sparkasse_MT940_StatementFileParser>();
        services.AddScoped<IStatementFile, Sparkasse_MT940_StatementFile>();
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));
        var sp = services.BuildServiceProvider();

        var accountService = new StubAccountService();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), accountService, sp.GetRequiredService<IStatementFileFactory>(), sp.GetServices<IStatementFileParser>(), NullLogger<StatementDraftService>.Instance, null);
        return (sut, db, owner.Id);
    }

    private static byte[] CreateMt940Bytes(string content)
        => Encoding.UTF8.GetBytes(content);

    private static string Block(
        string tag60 = "C260803EUR30653,36",
        string tag61 = "2609020901CR139,00N071NONREF",
        string tag62 = "C260901EUR30792,36")
        => ":20:STARTUMSE\r\n"
           + ":25:" + AccountIdentification + "\r\n"
           + ":28C:00000/001\r\n"
           + ":60F:" + tag60 + "\r\n"
           + ":61:" + tag61 + "\r\n"
           + ":86:" + Tag86Evidence + "\r\n"
           + ":62F:" + tag62 + "\r\n"
           + "-\r\n";

    private static string EvidenceFile()
        => "\r\n"
           + Block(tag60: "C260803EUR30653,36", tag61: "2609020901CR139,00N071NONREF", tag62: "C260901EUR30792,36")
           + Block(tag60: "C260901EUR30792,36", tag61: "2610021001CR139,00N071NONREF", tag62: "C261001EUR30931,36")
           + Block(tag60: "C261001EUR30931,36", tag61: "2611031102CR139,00N071NONREF", tag62: "C261102EUR31070,36").TrimEnd();

    /// <summary>
    /// Uploading a Sparkasse MT940 export whose derived IBAN matches an existing account must create a
    /// single draft containing every booked movement of all day blocks, automatically assigned to that
    /// account, with all fields mapped from the tags.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateSingleDraft_WithAllMovements()
    {
        var (sut, db, owner) = Create();
        var account = new Account(owner, AccountType.Giro, "Sparkassen-Giro", DerivedIban, Guid.NewGuid());
        db.Accounts.Add(account);
        db.SaveChanges();

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsMT940.TXT", CreateMt940Bytes(EvidenceFile()), CancellationToken.None))
        {
            Assert.Equal(account.Id, draft.DetectedAccountId);
            Assert.Equal(3, draft.Entries.Count);
            Assert.Contains(draft.Entries, e =>
                e.BookingDate == new DateTime(2026, 9, 1)
                && e.ValutaDate == new DateTime(2026, 9, 2)
                && e.Amount == 139.00m
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.Subject == SubjectToken
                && e.RecipientName == "Stromberg, Martin"
                && e.CurrencyCode == "EUR");
            counter++;
        }

        Assert.Equal(1, counter);
    }

    /// <summary>
    /// Without a matching account the draft must still be created - <c>DetectedAccountId</c> stays null
    /// so the existing assignment flow can take over; no account is created implicitly.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldCreateDraft_WithoutDetectedAccount_WhenIbanUnknown()
    {
        var (sut, _, owner) = Create();

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsMT940.TXT", CreateMt940Bytes(Block()), CancellationToken.None))
        {
            Assert.Null(draft.DetectedAccountId);
            Assert.Single(draft.Entries);
            counter++;
        }

        Assert.Equal(1, counter);
    }

    /// <summary>
    /// A re-import must be flagged as a duplicate: an existing <see cref="StatementEntry"/> with the same
    /// booking date, subject (the MREF+ token shared byte-identically with the CSV exports) and amount
    /// causes the new draft entry to be marked <see cref="StatementDraftEntryStatus.AlreadyBooked"/>
    /// instead of being booked twice.
    /// </summary>
    [Fact]
    public async Task CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists()
    {
        var (sut, db, owner) = Create();
        db.StatementEntries.Add(new StatementEntry(
            Guid.NewGuid(),
            new DateTime(2026, 11, 2),
            139.00m,
            SubjectToken,
            Guid.NewGuid().ToString("N"),
            "Stromberg, Martin",
            new DateTime(2026, 11, 3),
            "EUR",
            "SONST.GUTSCHRIFT",
            false,
            false));
        db.SaveChanges();

        var counter = 0;
        await foreach (var draft in sut.CreateDraftAsync(owner, "umsMT940.TXT", CreateMt940Bytes(Block(tag60: "C261001EUR30931,36", tag61: "2611031102CR139,00N071NONREF", tag62: "C261102EUR31070,36")), CancellationToken.None))
        {
            var entry = Assert.Single(draft.Entries);
            Assert.Equal(StatementDraftEntryStatus.AlreadyBooked, entry.Status);
            counter++;
        }

        Assert.Equal(1, counter);
    }
}
