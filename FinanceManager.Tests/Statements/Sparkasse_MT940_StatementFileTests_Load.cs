using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="Sparkasse_MT940_StatementFile.Load"/>: recognition of the SWIFT tag signature
/// (first non-blank line <c>:20:</c>; <c>:25:</c> and <c>:60F:</c>/<c>:60M:</c> within the first block,
/// tolerating leading blank lines, a trailing <c>-</c> without line break and decoded byte order marks),
/// negative cases where foreign content (Sparkasse CSVs, ING CSV, backup JSON, PDF binaries, plain text)
/// must not be claimed, encoding detection for Windows-1252 umlauts, and the end-to-end type resolution
/// through <see cref="StatementFileFactory"/> in both directions.
/// </summary>
public sealed class Sparkasse_MT940_StatementFileTests_Load
{
    private const string AccountIdentification = "40050150/0454091869";

    private const string Tag86Evidence =
        "166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n" +
        "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n" +
        "6608?32Stromberg, Martin";

    private static byte[] CreateMt940Bytes(string content, Encoding? encoding = null)
        => (encoding ?? Encoding.UTF8).GetBytes(content);

    private static string Block(
        string accountIdentification = AccountIdentification,
        string tag60 = "C260803EUR30653,36",
        string? tag61 = "2609020901CR139,00N071NONREF",
        string? tag86 = Tag86Evidence,
        string tag62 = "C260901EUR30792,36")
    {
        var builder = new StringBuilder();
        builder.Append(":20:STARTUMSE\r\n");
        builder.Append(":25:").Append(accountIdentification).Append("\r\n");
        builder.Append(":28C:00000/001\r\n");
        builder.Append(":60F:").Append(tag60).Append("\r\n");
        if (tag61 is not null)
        {
            builder.Append(":61:").Append(tag61).Append("\r\n");
        }

        if (tag86 is not null)
        {
            builder.Append(":86:").Append(tag86).Append("\r\n");
        }

        builder.Append(":62F:").Append(tag62).Append("\r\n");
        builder.Append("-\r\n");
        return builder.ToString();
    }

    private static string EvidenceFile()
        => "\r\n"
           + Block(tag60: "C260803EUR30653,36", tag61: "2609020901CR139,00N071NONREF", tag62: "C260901EUR30792,36")
           + Block(tag60: "C260901EUR30792,36", tag61: "2610021001CR139,00N071NONREF", tag62: "C261001EUR30931,36")
           + Block(tag60: "C261001EUR30931,36", tag61: "2611031102CR139,00N071NONREF", tag62: "C261102EUR31070,36").TrimEnd();

    private static Sparkasse_MT940_StatementFile CreateFile()
        => new(NullLogger<Sparkasse_MT940_StatementFile>.Instance);

    /// <summary>
    /// The evidenced export layout - three day blocks, a leading blank line and a closing <c>-</c>
    /// without a trailing line break - must be claimed by the new file type.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForMultiBlockFile()
    {
        var file = CreateFile();

        Assert.True(file.Load("umsMT940.TXT", CreateMt940Bytes(EvidenceFile())));
    }

    /// <summary>
    /// A minimal single-block file (only the signature tags) must be recognized as well.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForSingleBlock()
    {
        var file = CreateFile();

        Assert.True(file.Load("umsMT940.TXT", CreateMt940Bytes(Block())));
    }

    /// <summary>
    /// A file whose first block lacks either the <c>:25:</c> account identification or the
    /// <c>:60F:</c>/<c>:60M:</c> opening balance fails the signature and must not be claimed.
    /// </summary>
    /// <param name="omitTag25"><see langword="true"/> drops the <c>:25:</c> tag; <see langword="false"/> drops the <c>:60F:</c> tag.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Load_ShouldReturnFalse_WhenMissingTag25Or60(bool omitTag25)
    {
        var content = ":20:STARTUMSE\r\n"
            + (omitTag25 ? string.Empty : ":25:" + AccountIdentification + "\r\n")
            + ":28C:00000/001\r\n"
            + (omitTag25 ? ":60F:C260803EUR30653,36\r\n" : string.Empty)
            + ":62F:C260901EUR30792,36\r\n"
            + "-\r\n";
        var file = CreateFile();

        Assert.False(file.Load("umsMT940.TXT", CreateMt940Bytes(content)));
    }

    /// <summary>
    /// The signature is anchored on the first non-blank line: files starting with any other tag or with
    /// plain text must not be claimed even if MT940 tags appear later in the file.
    /// </summary>
    /// <param name="content">The candidate file content.</param>
    [Theory]
    [InlineData(":25:40050150/0454091869\r\n:20:STARTUMSE\r\n:60F:C260803EUR30653,36\r\n-\r\n")]
    [InlineData("beliebiger Text\r\n:20:STARTUMSE\r\n:25:40050150/0454091869\r\n:60F:C260803EUR30653,36\r\n-\r\n")]
    public void Load_ShouldReturnFalse_WhenFirstLineNotTag20(string content)
    {
        var file = CreateFile();

        Assert.False(file.Load("umsMT940.TXT", CreateMt940Bytes(content)));
    }

    /// <summary>
    /// A quoted Sparkasse transaction CSV from step 1 must not be claimed - its first line is a quoted
    /// header, not a <c>:20:</c> tag.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForSparkasseCsv()
    {
        var csv = "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"\r\n" +
                  "\"DE44500105170648489890\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"MREF+…\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"\r\n";
        var file = CreateFile();

        Assert.False(file.Load("umsatz-mt940.CSV", CreateMt940Bytes(csv)));
    }

    /// <summary>
    /// An ING transaction CSV must be left to <see cref="ING_Csv_StatementFile"/> - the
    /// <c>Umsatzanzeige</c> header line is no <c>:20:</c> tag.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForIngCsv()
    {
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                  "\r\n" +
                  "IBAN;DE50700500000007882995\r\n" +
                  "Bank;ING\r\n" +
                  "Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n";
        var file = CreateFile();

        Assert.False(file.Load("ing.csv", CreateMt940Bytes(csv)));
    }

    /// <summary>
    /// A backup NDJSON export starts with a JSON metadata line and must be left to
    /// <see cref="Backup_JSON_StatementFile"/>.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForBackupJson()
    {
        var json = "{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }\r\n";
        var file = CreateFile();

        Assert.False(file.Load("backup.ndjson", CreateMt940Bytes(json)));
    }

    /// <summary>
    /// Arbitrary text without the SWIFT tag structure falls through to the "not recognized" path.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForPlainText()
    {
        var file = CreateFile();

        Assert.False(file.Load("notes.txt", CreateMt940Bytes("Dies ist eine beliebige Textdatei.\r\n")));
    }

    /// <summary>
    /// Binary content is rejected by the NUL-byte check inside <see cref="TextStatementFile.Load"/> before
    /// the tag signature is even evaluated.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForPdfBytes()
    {
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n")
            .Concat(new byte[] { 0x00, 0x01, 0x02 })
            .ToArray();
        var file = CreateFile();

        Assert.False(file.Load("statement.pdf", pdfBytes));
    }

    /// <summary>
    /// Windows-1252 encoded MT940 exports must decode umlauts in the <c>?32</c> counterparty name
    /// losslessly while the tag signature still matches - the encoding detection is inherited from
    /// <see cref="TextStatementFile"/>.
    /// </summary>
    [Fact]
    public void Load_ShouldDetectCp1252_AndDecodeUmlauts()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var content = Block(tag86: "166?00SONST.GUTSCHRIFT?32Müller, Jürgen");
        var file = CreateFile();

        var loaded = file.Load("umlaut.TXT", CreateMt940Bytes(content, Encoding.GetEncoding(1252)));

        Assert.True(loaded);
        Assert.Contains(file.ReadContent(), line => line.Contains("Müller, Jürgen"));
    }

    /// <summary>
    /// A UTF-8 file written with a real byte order mark (<c>EF BB BF</c>) must be recognized: the decoded
    /// <c>U+FEFF</c> remnant on the first tag line is tolerated by the signature check.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForUtf8Bom()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Block())).ToArray();
        var file = CreateFile();

        Assert.True(file.Load("bom.TXT", bytes));
    }

    /// <summary>
    /// A UTF-16-LE file written with a real byte order mark (<c>FF FE</c>) must be recognized as well:
    /// the encoding detection inherited from <see cref="TextStatementFile"/> honors the BOM before the
    /// NUL-byte heuristic, and the <c>U+FEFF</c> remnant on the first decoded line is tolerated.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForUtf16LeBom()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(Block())).ToArray();
        var file = CreateFile();

        Assert.True(file.Load("bom-utf16.TXT", bytes));
    }

    /// <summary>
    /// With all file types registered in production order (MT940 appended after the step-1 CSV type), the
    /// factory must resolve the MT940 export to <see cref="Sparkasse_MT940_StatementFile"/> - proving no
    /// earlier registered type claims the file.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldResolveMt940()
    {
        var factory = CreateProductionOrderFactory();

        var resolved = factory.Load("umsMT940.TXT", CreateMt940Bytes(EvidenceFile()));

        Assert.IsType<Sparkasse_MT940_StatementFile>(resolved);
    }

    /// <summary>
    /// The reverse direction of collision-freedom: with the new type registered, ING CSVs, Sparkasse CSVs
    /// and backup files must still resolve to their existing file types and must not be claimed by the
    /// MT940 type.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles()
    {
        var factory = CreateProductionOrderFactory();

        var sparkasseCsv = "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"\r\n" +
                           "\"DE44500105170648489890\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"\r\n";
        var sparkasse = factory.Load("umsatz-mt940.CSV", CreateMt940Bytes(sparkasseCsv));
        Assert.IsType<Sparkasse_Csv_StatementFile>(sparkasse);

        var ingCsv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                     "\r\n" +
                     "IBAN;DE50700500000007882995\r\n" +
                     "Bank;ING\r\n";
        var ing = factory.Load("ing.csv", CreateMt940Bytes(ingCsv));
        Assert.IsType<ING_Csv_StatementFile>(ing);

        var backupJson = "{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }\r\n";
        var backup = factory.Load("backup.ndjson", CreateMt940Bytes(backupJson));
        Assert.IsType<Backup_JSON_StatementFile>(backup);
    }

    private static IStatementFileFactory CreateProductionOrderFactory()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IStatementFile, Barclays_PDF_StatementFile>();
        services.AddScoped<IStatementFile, Sparkasse_PDF_StatementFile>();
        services.AddScoped<IStatementFile, ING_PDF_StatementFile>();
        services.AddScoped<IStatementFile, ING_Csv_StatementFile>();
        services.AddScoped<IStatementFile, Wuestenrot_PDF_StatementFile>();
        services.AddScoped<IStatementFile, Backup_JSON_StatementFile>();
        services.AddScoped<IStatementFile, Sparkasse_Csv_StatementFile>();
        services.AddScoped<IStatementFile, Sparkasse_MT940_StatementFile>();
        services.AddScoped<IStatementFile, Sparkasse_Camt_StatementFile>();
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));
        return services.BuildServiceProvider().GetRequiredService<IStatementFileFactory>();
    }
}
