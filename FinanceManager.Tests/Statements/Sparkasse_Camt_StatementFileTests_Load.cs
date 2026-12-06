using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;
using System.Xml;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="Sparkasse_Camt_StatementFile.Load"/>: the ZIP signature gate, the archive
/// safety limits (entry count/name whitelist, per-entry and total uncompressed caps, compression
/// ratio, declared-vs-actual size), the camt.052 recognition signature
/// (<c>Document</c> + <c>camt.052.001.*</c> namespace + <c>BkToCstmrAcctRpt</c>), the complete
/// negative/collision matrix of foreign content, and the end-to-end type resolution through
/// <see cref="StatementFileFactory"/> in both directions.
/// </summary>
public sealed class Sparkasse_Camt_StatementFileTests_Load
{
    private static Sparkasse_Camt_StatementFile CreateFile()
        => new(NullLogger<Sparkasse_Camt_StatementFile>.Instance);

    /// <summary>
    /// Both evidenced archive versions (three day reports each) must be claimed by the new file
    /// type - v2 with the text form of <c>Sts</c>, v8 with the wrapped <c>Sts/Cd</c> form.
    /// </summary>
    /// <param name="v8"><see langword="true"/> builds the version-8 archive.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Load_ShouldReturnTrue_ForEvidenceArchives(bool v8)
    {
        var file = CreateFile();

        Assert.True(file.Load("export.zip", CamtTestData.EvidenceArchive(v8)));
        Assert.Equal(3, file.XmlEntries.Count);
    }

    /// <summary>
    /// An archive with a single camt document must be recognized as well.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForSingleXmlEntry()
    {
        var file = CreateFile();
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        Assert.True(file.Load("day.zip", zip));
        Assert.Single(file.XmlEntries);
    }

    /// <summary>
    /// Mixed namespace versions inside one archive are tolerated: the recognition demands only at
    /// least one camt document, and a valid v2 plus a valid v8 document both pass.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnTrue_ForMixedV2V8Entries()
    {
        var file = CreateFile();
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))),
            new ZipEntrySpec("b.xml", CamtTestData.V8Document(CamtTestData.Report(ntries: CamtTestData.Ntry(v8: true)))));

        Assert.True(file.Load("mixed.zip", zip));
        Assert.Equal(2, file.XmlEntries.Count);
    }

    /// <summary>
    /// Content that does not start with the <c>PK</c> ZIP signature must be rejected before any
    /// archive handling - plain text, CSV rows, PDF bytes and backup NDJSON all fail the gate.
    /// </summary>
    /// <param name="content">The foreign file content.</param>
    [Theory]
    [InlineData("beliebiger Text ohne ZIP-Signatur")]
    [InlineData("\"Auftragskonto\";\"Buchungstag\"\r\n\"DE44500105170648489890\";\"02.11.26\"")]
    [InlineData("%PDF-1.4\n1 0 obj\n<<>>")]
    [InlineData("{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }")]
    [InlineData(":20:STARTUMSE\r\n:25:40050150/0454091869\r\n-")]
    public void Load_ShouldReturnFalse_ForNonZipBytes(string content)
    {
        var file = CreateFile();

        Assert.False(file.Load("upload.bin", Encoding.UTF8.GetBytes(content)));
    }

    /// <summary>
    /// Null and empty byte arrays must surface as a plain "not recognized" - the guard runs before
    /// <see cref="BaseStatementFile.Load"/> which would throw on null.
    /// </summary>
    /// <param name="content">The candidate bytes.</param>
    [Theory]
    [MemberData(nameof(NullAndEmpty))]
    public void Load_ShouldReturnFalse_ForNullOrEmptyBytes(byte[]? content)
    {
        var file = CreateFile();

        Assert.False(file.Load("x.zip", content!));
    }

    /// <summary>Provides null and empty byte-array candidates.</summary>
    /// <returns>The theory data.</returns>
    public static IEnumerable<object?[]> NullAndEmpty()
    {
        yield return new object?[] { null };
        yield return new object?[] { Array.Empty<byte>() };
        yield return new object?[] { new byte[] { 0x50 } };
    }

    /// <summary>
    /// An empty but valid ZIP container carries no camt document and must not be claimed.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForEmptyZip()
    {
        var file = CreateFile();

        Assert.False(file.Load("empty.zip", CamtTestData.CreateZip()));
    }

    /// <summary>
    /// A <c>PK</c>-prefixed byte sequence that is not a readable archive (truncated) is rejected by
    /// the archive open path without throwing.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForTruncatedZip()
    {
        var valid = CamtTestData.CreateZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report())));
        var truncated = valid.Take(valid.Length / 2).ToArray();
        var file = CreateFile();

        Assert.False(file.Load("broken.zip", truncated));
    }

    /// <summary>
    /// A backup archive (<c>backup*.ndjson</c> entry) fails the <c>*.xml</c> entry whitelist and must
    /// never be claimed - the collision guard against the user backup format.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForBackupZip()
    {
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("backup.ndjson", "{\"Type\":\"Backup\",\"Version\":2}\r\n{}"));
        var file = CreateFile();

        Assert.False(file.Load("backup.zip", zip));
    }

    /// <summary>
    /// A foreign ZIP containing no <c>*.xml</c> entries at all must not be claimed.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForZipWithTextEntries()
    {
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("readme.txt", "Hallo Welt"));
        var file = CreateFile();

        Assert.False(file.Load("docs.zip", zip));
    }

    /// <summary>
    /// XML entries without the camt signature must not be claimed: a different namespace, a
    /// <c>Document</c> root without <c>BkToCstmrAcctRpt</c> and a <c>BkToCstmrAcctRpt</c> outside the
    /// <c>camt.052.001.*</c> namespace space all fail the peek.
    /// </summary>
    /// <param name="xml">The foreign XML content.</param>
    [Theory]
    [InlineData("<Document xmlns=\"urn:other:ns\"><BkToCstmrAcctRpt/></Document>")]
    [InlineData("<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.052.001.08\"><GrpHdr/></Document>")]
    [InlineData("<BkToCstmrAcctRpt xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.052.001.02\"><Rpt/></BkToCstmrAcctRpt>")]
    [InlineData("<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.053.001.08\"><BkToCstmrStmt/></Document>")]
    public void Load_ShouldReturnFalse_ForForeignXml(string xml)
    {
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("a.xml", xml));
        var file = CreateFile();

        Assert.False(file.Load("foreign.zip", zip));
    }

    /// <summary>
    /// The entry whitelist is strict: a non-XML file accompanying a valid camt document invalidates
    /// the whole archive (e.g. a <c>readme.txt</c> or a nested ZIP).
    /// </summary>
    /// <param name="foreignName">The offending entry name.</param>
    [Theory]
    [InlineData("readme.txt")]
    [InlineData("nested.zip")]
    [InlineData("payload.ndjson")]
    public void Load_ShouldReturnFalse_WhenNonXmlEntryAccompaniesCamt(string foreignName)
    {
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))),
            new ZipEntrySpec(foreignName, "fremder Inhalt"));
        var file = CreateFile();

        Assert.False(file.Load("mixed.zip", zip));
    }

    /// <summary>
    /// Entry names with directory or traversal segments (forward slash, backslash, drive letters,
    /// <c>..</c>) are rejected by the flat-name rule - the archive is discarded as a whole.
    /// </summary>
    /// <param name="name">The offending entry name.</param>
    [Theory]
    [InlineData("../evil.xml")]
    [InlineData("dir/report.xml")]
    [InlineData("dir\\report.xml")]
    [InlineData("C:/evil.xml")]
    [InlineData("__MACOSX/report.xml")]
    public void Load_ShouldReturnFalse_ForTraversalEntryNames(string name)
    {
        var zip = CamtTestData.CreateZip(new ZipEntrySpec(name, CamtTestData.V2Document(CamtTestData.Report())));
        var file = CreateFile();

        Assert.False(file.Load("traversal.zip", zip));
    }

    /// <summary>
    /// More than <see cref="SparkasseCamtFormat.MaxZipEntries"/> entries exceed the archive limit -
    /// a real export carries one document per booking day.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenTooManyEntries()
    {
        var entries = Enumerable.Range(0, 401)
            .Select(i => new ZipEntrySpec($"{i:D4}.xml", "<x/>"))
            .ToArray();
        var file = CreateFile();

        Assert.False(file.Load("many.zip", CamtTestData.CreateZip(entries)));
    }

    /// <summary>
    /// An entry that compresses beyond <see cref="SparkasseCamtFormat.MaxCompressionRatio"/> (a
    /// highly repetitive XML payload) is rejected as a zip-bomb suspect.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenCompressionRatioExceeded()
    {
        var repetitive = new string('A', 1_000_000);
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("bomb.xml", repetitive));
        var file = CreateFile();

        Assert.False(file.Load("bomb.zip", zip));
    }

    /// <summary>
    /// A single entry larger than <see cref="SparkasseCamtFormat.MaxUncompressedBytesPerEntry"/> is
    /// rejected on metadata - before a single byte is decompressed.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenEntryUncompressedTooLarge()
    {
        var content = CamtTestData.ModeratelyCompressibleContent(11_000_000, 500_000);
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("big.xml", content));
        var file = CreateFile();

        Assert.False(file.Load("big.zip", zip));
    }

    /// <summary>
    /// Six 9 MB entries stay below the per-entry cap and (kept moderately compressible) below the
    /// ratio limit, but their declared total exceeds
    /// <see cref="SparkasseCamtFormat.MaxTotalUncompressedBytes"/> - the absolute zip-bomb ceiling.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenTotalUncompressedTooLarge()
    {
        var entries = Enumerable.Range(0, 6)
            .Select(i => new ZipEntrySpec($"{i}.xml", CamtTestData.ModeratelyCompressibleContent(9_000_000, 400_000)))
            .ToArray();
        var file = CreateFile();

        Assert.False(file.Load("huge.zip", CamtTestData.CreateZip(entries)));
    }

    /// <summary>
    /// An archive larger than <see cref="SparkasseCamtFormat.MaxCompressedZipBytes"/> is rejected on
    /// the compressed-size gate (mirroring the upload ceiling).
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenCompressedZipTooLarge()
    {
        var bytes = new byte[SparkasseCamtFormat.MaxCompressedZipBytes + 1];
        bytes[0] = 0x50;
        bytes[1] = 0x4B;
        var file = CreateFile();

        Assert.False(file.Load("toolarge.zip", bytes));
    }

    /// <summary>
    /// A declared uncompressed size that does not match the actually extracted bytes indicates a
    /// manipulated archive and is rejected after the bounded extraction.
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_WhenDeclaredSizeMismatch()
    {
        var content = CamtTestData.V2Document(CamtTestData.Report());
        var zip = CamtTestData.CreateZipWithPatchedUncompressedSize("a.xml", content, content.Length + 4096);
        var file = CreateFile();

        Assert.False(file.Load("patched.zip", zip));
    }

    /// <summary>
    /// A document carrying a DTD (<c>&lt;!DOCTYPE</c> with an entity declaration) must be rejected:
    /// the hardened reader settings prohibit DTD processing, so the XXE probe fails the camt
    /// signature peek - the archive is simply "not recognized".
    /// </summary>
    [Fact]
    public void Load_ShouldReturnFalse_ForDoctypeEntityDeclaration()
    {
        var xxe = "<?xml version=\"1.0\"?>"
            + "<!DOCTYPE Document [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]>"
            + "<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.052.001.02\">"
            + "<BkToCstmrAcctRpt><Rpt>&xxe;</Rpt></BkToCstmrAcctRpt></Document>";
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("a.xml", xxe));
        var file = CreateFile();

        Assert.False(file.Load("xxe.zip", zip));
    }

    /// <summary>
    /// The hardened reader settings pin their security contract: DTD processing is prohibited and
    /// <see cref="XmlReaderSettings.MaxCharactersFromEntities"/> stays at <c>0</c> - the unbounded
    /// default, which is moot because prohibited DTDs cannot declare entities.
    /// </summary>
    [Fact]
    public void SafeXmlReaderSettings_ShouldProhibitDtds_WithUnboundedEntityLimit()
    {
        Assert.Equal(DtdProcessing.Prohibit, SparkasseCamtFormat.SafeXmlReaderSettings.DtdProcessing);
        Assert.Equal(0L, SparkasseCamtFormat.SafeXmlReaderSettings.MaxCharactersFromEntities);
    }

    /// <summary>
    /// <see cref="Sparkasse_Camt_StatementFile.Load"/> is re-entrant: a second call resets
    /// <see cref="Sparkasse_Camt_StatementFile.XmlEntries"/> - the double-load path of
    /// <c>AddStatementDetailsAsync</c> must not accumulate stale entries.
    /// </summary>
    [Fact]
    public void Load_ShouldResetXmlEntries_OnEveryCall()
    {
        var file = CreateFile();
        Assert.True(file.Load("a.zip", CamtTestData.EvidenceArchive(false)));
        Assert.Equal(3, file.XmlEntries.Count);

        var single = CamtTestData.CreateZip(new ZipEntrySpec("one.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));
        Assert.True(file.Load("b.zip", single));
        Assert.Single(file.XmlEntries);

        Assert.False(file.Load("c.zip", Encoding.UTF8.GetBytes("kein archiv")));
        Assert.Empty(file.XmlEntries);
    }

    /// <summary>
    /// <see cref="Sparkasse_Camt_StatementFile.ReadContent"/> returns the XML document of every
    /// extracted entry - and must stay safe when a foreign parser without a type check consumes it
    /// (the backup JSON parser calls <see cref="IStatementFile.ReadContent"/> on every file type).
    /// </summary>
    [Fact]
    public void ReadContent_ShouldReturnXmlPerEntry_AndStaySafeForForeignParsers()
    {
        var file = CreateFile();
        Assert.True(file.Load("a.zip", CamtTestData.EvidenceArchive(false)));

        var contents = file.ReadContent().ToList();
        Assert.Equal(3, contents.Count);
        Assert.All(contents, c => Assert.Contains("BkToCstmrAcctRpt", c));

        var backupParser = new Backup_JSON_StatementFileParser();
        Assert.Null(backupParser.Parse(file));
    }

    /// <summary>
    /// With all file types registered in production order (camt appended), the factory must resolve
    /// a camt archive to <see cref="Sparkasse_Camt_StatementFile"/> - proving no earlier registered
    /// type claims the ZIP container.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldResolveCamt()
    {
        var factory = CreateProductionOrderFactory();

        var resolved = factory.Load("export.zip", CamtTestData.EvidenceArchive(false));

        Assert.IsType<Sparkasse_Camt_StatementFile>(resolved);
    }

    /// <summary>
    /// A foreign ZIP (a user backup container) is claimed by no registered type and resolves to
    /// <see langword="null"/>.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldReturnNull_ForForeignBackupZip()
    {
        var factory = CreateProductionOrderFactory();
        var zip = CamtTestData.CreateZip(new ZipEntrySpec("backup.ndjson", "{\"Type\":\"Backup\",\"Version\":2}\r\n{}"));

        Assert.Null(factory.Load("backup.zip", zip));
    }

    /// <summary>
    /// The reverse direction of collision-freedom: with the camt type registered, existing formats
    /// (Sparkasse CSV, ING CSV, backup NDJSON, MT940) must still resolve to their own file types.
    /// </summary>
    [Fact]
    public void FactoryLoad_ShouldStillResolveExistingTypes_ForForeignFiles()
    {
        var factory = CreateProductionOrderFactory();

        var sparkasseCsv = "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"\r\n" +
                           "\"DE44500105170648489890\";\"02.11.26\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"\r\n";
        Assert.IsType<Sparkasse_Csv_StatementFile>(factory.Load("umsatz.CSV", Encoding.UTF8.GetBytes(sparkasseCsv)));

        var ingCsv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\nIBAN;DE50700500000007882995\r\nBank;ING\r\n";
        Assert.IsType<ING_Csv_StatementFile>(factory.Load("ing.csv", Encoding.UTF8.GetBytes(ingCsv)));

        var backupJson = "{\"Type\":\"Backup\",\"Version\":2}\r\n{ \"BankAccounts\": [] }\r\n";
        Assert.IsType<Backup_JSON_StatementFile>(factory.Load("backup.ndjson", Encoding.UTF8.GetBytes(backupJson)));

        var mt940 = ":20:STARTUMSE\r\n:25:40050150/0454091869\r\n:28C:00000/001\r\n"
                    + ":60F:C260803EUR30653,36\r\n:61:2609020901CR139,00N071NONREF\r\n"
                    + ":62F:C260901EUR30792,36\r\n-\r\n";
        Assert.IsType<Sparkasse_MT940_StatementFile>(factory.Load("umsMT940.TXT", Encoding.UTF8.GetBytes(mt940)));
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
