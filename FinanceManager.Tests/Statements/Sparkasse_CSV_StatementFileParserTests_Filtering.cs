using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the filtering and error semantics of <see cref="Sparkasse_CSV_StatementFileParser"/>: only rows
/// whose <c>Info</c> column reads <c>Umsatz gebucht</c> produce movements, empty lines are tolerated, and
/// every malformed input (foreign file type, wrong field count, unparseable required fields, no booked
/// rows at all) yields <see langword="null"/> - never an exception or a partial result.
/// </summary>
public sealed class Sparkasse_CSV_StatementFileParserTests_Filtering
{
    private const string Iban = "DE44500105170648489890";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private sealed class FakeLineStatementFile : IStatementFile
    {
        private readonly IReadOnlyList<string> _lines;
        public FakeLineStatementFile(string fileName, IReadOnlyList<string> lines) { FileName = fileName; _lines = lines; }
        public string FileName { get; }
        public bool Load(string fileName, byte[] fileBytes) => true;
        public IEnumerable<string> ReadContent() => _lines;
    }

    private static byte[] CreateSparkasseCsvBytes(string content, Encoding? encoding = null)
        => (encoding ?? Encoding.UTF8).GetBytes(content);

    private static string Row17(string info = "Umsatz gebucht", string bookingDate = "02.11.26", string amount = "139,00")
        => $"\"{Iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"{info}\";\"\"";

    private static string Csv17(params string[] rows) => Header17 + "\r\n" + string.Join("\r\n", rows) + "\r\n";

    private static Sparkasse_CSV_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_CSV_StatementFileParser>.Instance);

    private static Sparkasse_Csv_StatementFile LoadFile(string content)
    {
        var file = new Sparkasse_Csv_StatementFile(NullLogger<Sparkasse_Csv_StatementFile>.Instance);
        Assert.True(file.Load("sparkasse.csv", CreateSparkasseCsvBytes(content)), "Sparkasse_Csv_StatementFile should load the CSV");
        return file;
    }

    /// <summary>
    /// Rows whose <c>Info</c> status is anything other than <c>Umsatz gebucht</c> must be skipped before
    /// their fields are evaluated, so a differently shaped or empty status never breaks the import.
    /// </summary>
    /// <param name="info">The status text written into the skipped row's <c>Info</c> column.</param>
    [Theory]
    [InlineData("Vorgemerkt")]
    [InlineData("")]
    public void Parse_ShouldSkipRows_WhenInfoNotBooked(string info)
    {
        var content = Csv17(Row17(info: info), Row17());

        var result = CreateParser().Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
    }

    /// <summary>
    /// A file in which every data row is filtered out must return <see langword="null"/> rather than an
    /// empty result, matching the "no usable content means not parseable" convention.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_WhenNoBookedRows()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17(info: "Vorgemerkt"))));

        Assert.Null(result);
    }

    /// <summary>
    /// Blank lines between the header and the data rows - or a trailing newline at the file end - must be
    /// ignored instead of being treated as malformed CSV rows.
    /// </summary>
    [Fact]
    public void Parse_ShouldSkipEmptyLines()
    {
        var content = Header17 + "\r\n" + "\r\n" + Row17() + "\r\n" + "\r\n" + Row17(bookingDate: "01.10.26") + "\r\n";

        var result = CreateParser().Parse(LoadFile(content));

        var statement = Assert.Single(result!);
        Assert.Equal(2, statement.Movements.Count);
    }

    /// <summary>
    /// A statement file of any other type must be declined with <see langword="null"/> so the parser probe
    /// loop in the pipeline can continue with the next parser.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_ForForeignStatementFileType()
    {
        var fakeFile = new FakeLineStatementFile("foreign.csv", new[] { Header17, Row17() });

        var result = CreateParser().Parse(fakeFile);

        Assert.Null(result);
    }

    /// <summary>
    /// A data row that splits into a different number of fields than the header indicates a damaged file;
    /// the all-or-nothing rule requires <see langword="null"/> for the whole file, not a partial import.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_WhenRowFieldCountDiffers()
    {
        var shortRow = $"\"{Iban}\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\"";
        var content = Csv17(Row17(), shortRow);

        var result = CreateParser().Parse(LoadFile(content));

        Assert.Null(result);
    }

    /// <summary>
    /// A required field that does not fit its strict format (<c>TT.MM.JJ</c> for <c>Buchungstag</c>, a
    /// decimal-comma number for <c>Betrag</c>) marks the file as damaged and must yield
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="bookingDate">Value written into the <c>Buchungstag</c> column.</param>
    /// <param name="amount">Value written into the <c>Betrag</c> column.</param>
    [Theory]
    [InlineData("2026-11-02", "139,00")]
    [InlineData("2.11.26", "139,00")]
    [InlineData("02.11.26", "abc")]
    public void Parse_ShouldReturnNull_WhenRequiredFieldUnparseable(string bookingDate, string amount)
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17(bookingDate: bookingDate, amount: amount))));

        Assert.Null(result);
    }
}
