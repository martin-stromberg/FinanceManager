using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the field mapping of <see cref="Sparkasse_CSV_StatementFileParser"/> for each known header
/// variant: booking/valuta dates incl. the two-digit-year pivot rule, signed amounts with German decimal
/// comma, <see cref="StatementMovement.Subject"/> (empty vs. the unchanged MREF+ token of the MT940
/// variant), counterparty, currency, the <c>Valutadatum</c> fallback and the <c>Auftragskonto</c>-based
/// header fields.
/// </summary>
public sealed class Sparkasse_CSV_StatementFileParserTests_FieldMapping
{
    private const string Iban = "DE44500105170648489890";
    private const string Mt940Token = "MREF+E000000000001.01.20200001CRED+DE00ZZZ00000000000";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private const string Header16 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\"";

    private const string Header11 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"";

    private static byte[] CreateSparkasseCsvBytes(string content, Encoding? encoding = null)
        => (encoding ?? Encoding.UTF8).GetBytes(content);

    private static string Row17(
        string iban = Iban,
        string bookingDate = "02.11.26",
        string valutaDate = "03.11.26",
        string amount = "139,00",
        string counterparty = "Musterperson, Max",
        string subject = "",
        string info = "Umsatz gebucht")
        => $"\"{iban}\";\"{bookingDate}\";\"{valutaDate}\";\"SONST.GUTSCHRIFT\";\"{subject}\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"{counterparty}\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"{info}\";\"\"";

    private static string Row16(
        string iban = Iban,
        string bookingDate = "02.11.26",
        string valutaDate = "03.11.26",
        string amount = "139,00",
        string counterparty = "Musterperson, Max",
        string subject = "",
        string info = "Umsatz gebucht")
        => $"\"{iban}\";\"{bookingDate}\";\"{valutaDate}\";\"SONST.GUTSCHRIFT\";\"{subject}\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"{counterparty}\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"{info}\"";

    private static string Row11(
        string iban = Iban,
        string bookingDate = "02.11.26",
        string valutaDate = "03.11.26",
        string amount = "139,00",
        string counterparty = "Musterperson, Max",
        string subject = Mt940Token,
        string info = "Umsatz gebucht")
        => $"\"{iban}\";\"{bookingDate}\";\"{valutaDate}\";\"SONST.GUTSCHRIFT\";\"{subject}\";\"{counterparty}\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"{info}\"";

    private static string Csv17(params string[] rows) => Header17 + "\r\n" + string.Join("\r\n", rows) + "\r\n";
    private static string Csv16(params string[] rows) => Header16 + "\r\n" + string.Join("\r\n", rows) + "\r\n";
    private static string Csv11(params string[] rows) => Header11 + "\r\n" + string.Join("\r\n", rows) + "\r\n";

    private static Sparkasse_CSV_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_CSV_StatementFileParser>.Instance);

    private static Sparkasse_Csv_StatementFile LoadFile(string content, Encoding? encoding = null)
    {
        var file = new Sparkasse_Csv_StatementFile(NullLogger<Sparkasse_Csv_StatementFile>.Instance);
        Assert.True(file.Load("sparkasse.csv", CreateSparkasseCsvBytes(content, encoding)), "Sparkasse_Csv_StatementFile should load the CSV");
        return file;
    }

    /// <summary>
    /// A full-layout row must map every relevant column onto the movement: two-digit-year dates expanded
    /// into 2026, a positive decimal-comma amount, empty subject (the variant exports no purpose text),
    /// counterparty, posting description and currency.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapAllFields_For17ColumnVariant()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17())));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 11, 3), movement.ValutaDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal(string.Empty, movement.Subject);
        Assert.Equal("Musterperson, Max", movement.Counterparty);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.Equal("EUR", movement.CurrencyCode);
    }

    /// <summary>
    /// The camt.052-as-CSV variant (identical columns minus <c>Kategorie</c>) must produce the same mapping -
    /// the header-name resolution makes the missing extra column irrelevant.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapFields_For16ColumnVariant()
    {
        var result = CreateParser().Parse(LoadFile(Csv16(Row16())));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 11, 3), movement.ValutaDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal(string.Empty, movement.Subject);
        Assert.Equal("Musterperson, Max", movement.Counterparty);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.Equal("EUR", movement.CurrencyCode);
    }

    /// <summary>
    /// In the MT940-as-CSV variant the <c>Verwendungszweck</c> column carries the MT940 reference token; it
    /// must land in <see cref="StatementMovement.Subject"/> verbatim so identical re-imports produce
    /// identical duplicate keys. The <c>Kontonummer</c>/<c>BLZ</c> counterparty columns are ignored.
    /// </summary>
    [Fact]
    public void Parse_ShouldKeepMt940TokenAsSubject_For11ColumnVariant()
    {
        var result = CreateParser().Parse(LoadFile(Csv11(Row11())));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(Mt940Token, movement.Subject);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal("Musterperson, Max", movement.Counterparty);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.Equal("EUR", movement.CurrencyCode);
    }

    /// <summary>
    /// The fixed pivot rule for the <c>TT.MM.JJ</c> layout: years 00-49 expand into the 2000s, years 50-99
    /// into the 1900s - matching the documented <c>TwoDigitYearMax</c> semantics of the existing parsers.
    /// </summary>
    /// <param name="twoDigitYear">The two-digit year written into the <c>Buchungstag</c>/<c>Valutadatum</c> fields.</param>
    /// <param name="expectedYear">The expanded four-digit year the parser must produce.</param>
    [Theory]
    [InlineData("26", 2026)]
    [InlineData("00", 2000)]
    [InlineData("49", 2049)]
    [InlineData("50", 1950)]
    [InlineData("99", 1999)]
    public void Parse_ShouldApplyPivotRule_ForTwoDigitYear(string twoDigitYear, int expectedYear)
    {
        var row = Row17(bookingDate: $"02.11.{twoDigitYear}", valutaDate: $"03.11.{twoDigitYear}");

        var result = CreateParser().Parse(LoadFile(Csv17(row)));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(expectedYear, 11, 2), movement.BookingDate);
        Assert.Equal(new DateTime(expectedYear, 11, 3), movement.ValutaDate);
    }

    /// <summary>
    /// A leading minus sign in the German-formatted amount must be preserved so debit rows stay negative.
    /// </summary>
    [Fact]
    public void Parse_ShouldKeepNegativeSign_ForDebitAmount()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17(amount: "-206,44"))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(-206.44m, movement.Amount);
    }

    /// <summary>
    /// An empty <c>Valutadatum</c> must fall back to the booking date instead of failing or producing a
    /// default date - a documented optional-field rule.
    /// </summary>
    [Fact]
    public void Parse_ShouldFallbackValutaDateToBookingDate_WhenEmpty()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17(valutaDate: ""))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 11, 2), movement.ValutaDate);
    }

    /// <summary>
    /// The trimmed <c>Auftragskonto</c> value drives both <see cref="StatementHeader.IBAN"/> (used for the
    /// automatic account assignment) and <see cref="StatementHeader.AccountNumber"/> (used as draft name).
    /// </summary>
    [Fact]
    public void Parse_ShouldSetHeaderFields_FromAuftragskonto()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17())));

        var header = Assert.Single(result!).Header;
        Assert.Equal(Iban, header.IBAN);
        Assert.Equal(Iban, header.AccountNumber);
    }

    /// <summary>
    /// A Windows-1252 encoded file must keep umlauts intact through the whole pipeline - encoding detection
    /// in <see cref="TextStatementFile.Load"/>, quoted-CSV splitting and counterparty mapping.
    /// </summary>
    [Fact]
    public void Parse_ShouldDecodeCp1252Umlaut_ForCounterparty()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var file = LoadFile(Csv17(Row17(counterparty: "Müller, Jürgen")), Encoding.GetEncoding(1252));

        var result = CreateParser().Parse(file);

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("Müller, Jürgen", movement.Counterparty);
    }

    /// <summary>
    /// A file with a real UTF-8 byte order mark (<c>EF BB BF</c>) must parse identically to its BOM-less
    /// equivalent - the decoded <c>U+FEFF</c> remnant at the start of the header line is tolerated by the
    /// quoted-CSV signature.
    /// </summary>
    [Fact]
    public void Parse_ShouldProduceMovements_ForUtf8BomFile()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Csv17(Row17()))).ToArray();
        var file = new Sparkasse_Csv_StatementFile(NullLogger<Sparkasse_Csv_StatementFile>.Instance);
        Assert.True(file.Load("bom.csv", bytes), "Sparkasse_Csv_StatementFile should load the UTF-8 BOM CSV");

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(139.00m, movement.Amount);
    }
}
