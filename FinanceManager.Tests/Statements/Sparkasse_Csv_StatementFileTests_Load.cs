using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="Sparkasse_Csv_StatementFile.Load"/>: recognition of all three known Sparkasse CSV
/// header variants (full export, camt.052-as-CSV and MT940-as-CSV), negative cases where foreign content
/// (ING CSV, backup JSON, PDF binaries, generic or unquoted CSVs) must not be claimed, encoding detection
/// (Windows-1252 umlauts, UTF-8 and UTF-16 byte order marks), and the end-to-end type resolution
/// through <see cref="StatementFileFactory"/> in both directions.
/// </summary>
public sealed class Sparkasse_Csv_StatementFileTests_Load
{
    private const string Iban = "DE44500105170648489890";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private const string Header16 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\"";

    private const string Header11 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"";

    private static byte[] CreateSparkasseCsvBytes(string content, Encoding? encoding = null)
        => (encoding ?? Encoding.UTF8).GetBytes(content);

    private static string Row17(string counterparty = "Musterperson, Max")
        => $"\"{Iban}\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"{counterparty}\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\";\"\"";

    private static string Row16()
        => $"\"{Iban}\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"";

    private static string Row11()
        => $"\"{Iban}\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"MREF+E000000000001.01.20200001CRED+DE00ZZZ00000000000\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"";

    private static string Csv17() => Header17 + "\r\n" + Row17() + "\r\n";
    private static string Csv16() => Header16 + "\r\n" + Row16() + "\r\n";
    private static string Csv11() => Header11 + "\r\n" + Row11() + "\r\n";

    private static Sparkasse_Csv_StatementFile CreateFile()
        => new(NullLogger<Sparkasse_Csv_StatementFile>.Instance);

    /// <summary>
    /// The full Sparkasse export layout (the variant with the trailing <c>Kategorie</c> column) must be
    /// claimed by the new file type based on its quoted header signature alone.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_For17ColumnVariant()
    {
        var file = CreateFile();

        Assert.True(file.Load("umsatz-csv.CSV", CreateSparkasseCsvBytes(Csv17())));
    }

    /// <summary>
    /// The camt.052-as-CSV variant (same columns minus <c>Kategorie</c>; the v2 and v8 exports are
    /// content-identical, so a single representative covers both) must be recognized as well.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_For16ColumnVariant()
    {
        var file = CreateFile();

        Assert.True(file.Load("umsatz-camt52.CSV", CreateSparkasseCsvBytes(Csv16())));
    }

    /// <summary>
    /// The MT940-as-CSV variant with its reduced column set (<c>Kontonummer</c>/<c>BLZ</c> instead of
    /// <c>Kontonummer/IBAN</c>/<c>BIC (SWIFT-Code)</c> and no camt fields) must be recognized.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_For11ColumnVariant()
    {
        var file = CreateFile();

        Assert.True(file.Load("umsatz-mt940.CSV", CreateSparkasseCsvBytes(Csv11())));
    }

    /// <summary>
    /// An ING transaction CSV (unquoted, recognized via its <c>Bank;ING</c> marker) must not be claimed by
    /// the Sparkasse file type - the unquoted header already fails the quoted-CSV signature.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForIngCsv()
    {
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                  "\r\n" +
                  "IBAN;DE50700500000007882995\r\n" +
                  "Bank;ING\r\n" +
                  "Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Testempfänger;Überweisung;Ihr Einkauf;2.776,45;EUR;-206,44;EUR\r\n";
        var file = CreateFile();

        Assert.False(file.Load("ing.csv", CreateSparkasseCsvBytes(csv)));
    }

    /// <summary>
    /// A backup NDJSON export starts with a JSON metadata line, which is neither quoted nor a CSV header -
    /// it must be left to <see cref="Backup_JSON_StatementFile"/>.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForBackupJson()
    {
        var json = "{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }\r\n";
        var file = CreateFile();

        Assert.False(file.Load("backup.ndjson", CreateSparkasseCsvBytes(json)));
    }

    /// <summary>
    /// Binary content is rejected by the NUL-byte check inside <see cref="TextStatementFile.Load"/> before
    /// the header signature is even evaluated.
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
    /// An arbitrary CSV - even a fully quoted one - that lacks the required Sparkasse header names must not
    /// be claimed; it falls through to the "not recognized" path.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForGenericCsv()
    {
        var csv = "\"Datum\";\"Text\";\"Summe\"\r\n\"02.11.26\";\"Einkauf\";\"-9,99\"\r\n";
        var file = CreateFile();

        Assert.False(file.Load("other.csv", CreateSparkasseCsvBytes(csv)));
    }

    /// <summary>
    /// The identical header names in an unquoted layout must be rejected: full quoting of every field is
    /// part of the format signature and keeps ordinary semicolon CSVs from being claimed.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForUnquotedHeader()
    {
        var csv = "Auftragskonto;Buchungstag;Valutadatum;Buchungstext;Verwendungszweck;Beguenstigter/Zahlungspflichtiger;Betrag;Waehrung;Info\r\n" +
                  $"{Iban};02.11.26;03.11.26;SONST.GUTSCHRIFT;;Musterperson, Max;139,00;EUR;Umsatz gebucht\r\n";
        var file = CreateFile();

        Assert.False(file.Load("unquoted.csv", CreateSparkasseCsvBytes(csv)));
    }

    /// <summary>
    /// Sparkasse exports are commonly Windows-1252 encoded: the encoding detection inherited from
    /// <see cref="TextStatementFile"/> must decode umlauts in counterparty/subject fields losslessly while
    /// the header signature still matches.
    /// </summary>
    [Fact]
    public void Load_ShouldDetectCp1252_AndDecodeUmlauts()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var csv = Header17 + "\r\n" + Row17("Müller, Jürgen") + "\r\n";
        var file = CreateFile();

        var loaded = file.Load("umlaut.csv", CreateSparkasseCsvBytes(csv, Encoding.GetEncoding(1252)));

        Assert.True(loaded);
        Assert.Contains(file.ReadContent(), line => line.Contains("Müller, Jürgen"));
    }

    /// <summary>
    /// A UTF-8 file written with a real byte order mark (<c>EF BB BF</c>) must decode to the same
    /// recognizable header line - the preamble bytes are prepended explicitly because
    /// <see cref="Encoding.GetBytes(string)"/> never emits the preamble on its own.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForUtf8Bom()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Csv17())).ToArray();
        var file = CreateFile();

        Assert.True(file.Load("bom.csv", bytes));
    }

    /// <summary>
    /// A UTF-16-LE file written with a real byte order mark (<c>FF FE</c>) must be recognized as well:
    /// the encoding detection inherited from <see cref="TextStatementFile"/> honors the BOM before the
    /// NUL-byte heuristic, and the <c>U+FEFF</c> remnant on the first decoded line is tolerated by the
    /// header signature check.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForUtf16LeBom()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(Csv17())).ToArray();
        var file = CreateFile();

        Assert.True(file.Load("bom-utf16.csv", bytes));
    }

    /// <summary>
    /// With all file types registered in production order, the factory must resolve every Sparkasse CSV
    /// variant to <see cref="Sparkasse_Csv_StatementFile"/> - proving the signature is reached by the
    /// regular detection pipeline, not just when probed directly.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldResolveSparkasseCsv_ForAllVariants()
    {
        var factory = CreateProductionOrderFactory();
        var contents = new[] { Csv17(), Csv16(), Csv11() };

        foreach (var content in contents)
        {
            var resolved = factory.Load("sparkasse.csv", CreateSparkasseCsvBytes(content));

            Assert.IsType<Sparkasse_Csv_StatementFile>(resolved);
        }
    }

    /// <summary>
    /// The reverse direction of collision-freedom: with the new type registered last, ING CSVs and backup
    /// files must still resolve to their existing file types and must not be claimed by the Sparkasse type.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles()
    {
        var factory = CreateProductionOrderFactory();

        var ingCsv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                     "\r\n" +
                     "IBAN;DE50700500000007882995\r\n" +
                     "Bank;ING\r\n";
        var ing = factory.Load("ing.csv", CreateSparkasseCsvBytes(ingCsv));
        Assert.IsType<ING_Csv_StatementFile>(ing);

        var backupJson = "{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }\r\n";
        var backup = factory.Load("backup.ndjson", CreateSparkasseCsvBytes(backupJson));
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
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));
        return services.BuildServiceProvider().GetRequiredService<IStatementFileFactory>();
    }
}
