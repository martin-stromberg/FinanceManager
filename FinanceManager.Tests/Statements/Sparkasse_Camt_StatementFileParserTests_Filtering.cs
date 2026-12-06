using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the failure semantics of <see cref="Sparkasse_Camt_StatementFileParser"/>: skippable
/// content (non-<c>BOOK</c> entries in both status forms, foreign XML entries in the archive,
/// absent optional blocks) vs. archive-rejecting structural violations (broken XML, a report
/// without <c>Acct/Id</c>, a booked entry with missing/unparseable mandatory fields) and foreign
/// file types.
/// </summary>
public sealed class Sparkasse_Camt_StatementFileParserTests_Filtering
{
    private static Sparkasse_Camt_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_Camt_StatementFileParser>.Instance);

    private static Sparkasse_Camt_StatementFile LoadZip(params ZipEntrySpec[] entries)
    {
        var file = new Sparkasse_Camt_StatementFile(NullLogger<Sparkasse_Camt_StatementFile>.Instance);
        Assert.True(file.Load("export.zip", CamtTestData.CreateZip(entries)), "Sparkasse_Camt_StatementFile should load the archive");
        return file;
    }

    /// <summary>
    /// An entry whose status is not <c>BOOK</c> (pending <c>PDNG</c>) is skipped - in both the
    /// version-2 text form and the version-8 <c>Cd</c> wrapper - while the booked sibling entries
    /// still produce movements.
    /// </summary>
    /// <param name="v8"><see langword="true"/> uses the version-8 status form.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Parse_ShouldSkipNonBookedEntries(bool v8)
    {
        var ntries = CamtTestData.Ntry(v8: v8, status: "PDNG", bookingDate: "2026-09-01")
                   + CamtTestData.Ntry(v8: v8, status: "BOOK", bookingDate: "2026-09-02");
        var doc = v8
            ? CamtTestData.V8Document(CamtTestData.Report(ntries: ntries))
            : CamtTestData.V2Document(CamtTestData.Report(ntries: ntries));

        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml", doc)));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 9, 2), movement.BookingDate);
    }

    /// <summary>
    /// An archive whose reports carry only non-booked entries yields no movement at all and is
    /// rejected - an empty draft is never produced.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_WhenNoBookedEntryExists()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(status: "PDNG"))))));

        Assert.Null(result);
    }

    /// <summary>
    /// <c>Bal</c> nodes never produce movements: a report with balances only and no entries is
    /// skipped, not imported.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_ForReportWithBalancesOnly()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                balances: CamtTestData.Balances("PRCD", "2026-08-31", "CLBD", "2026-09-01"))))));

        Assert.Null(result);
    }

    /// <summary>
    /// A non-camt XML entry inside the archive is skipped - the recognition only demanded at least
    /// one camt document - and does not disturb the parsing of the real reports.
    /// </summary>
    [Fact]
    public void Parse_ShouldSkipForeignXmlEntry()
    {
        var file = LoadZip(new ZipEntrySpec("foreign.xml", "<Document xmlns=\"urn:other:ns\"><Whatever/></Document>"),
            new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        var result = CreateParser().Parse(file);

        Assert.Single(Assert.Single(result!).Movements);
    }

    /// <summary>
    /// The parser applies the same signature strictness as the streaming recognition peek: a
    /// <c>Document</c> whose first child element is not <c>BkToCstmrAcctRpt</c> is skipped as a
    /// foreign XML entry instead of being parsed via the report element at a later child position.
    /// </summary>
    [Fact]
    public void Parse_ShouldSkipEntry_WhenBkToCstmrAcctRptIsNotFirstChild()
    {
        var misplaced = "<?xml version=\"1.0\"?>"
            + "<Document xmlns=\"" + CamtTestData.V2Namespace + "\"><GrpHdr/>"
            + "<BkToCstmrAcctRpt>" + CamtTestData.Report(
                accountXml: CamtTestData.OtherAccount("WEIRD"),
                ntries: CamtTestData.Ntry()) + "</BkToCstmrAcctRpt></Document>";
        var file = LoadZip(
            new ZipEntrySpec("misplaced.xml", misplaced),
            new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Equal(CamtTestData.Iban, statement.Header.IBAN);
        Assert.Single(statement.Movements);
    }

    /// <summary>
    /// A crafted entry name carrying control characters is flattened before it reaches a log
    /// message - a forged name must never inject additional log lines (log forging).
    /// </summary>
    [Fact]
    public void Parse_ShouldLogSanitizedEntryName_WithoutControlCharacters()
    {
        var logger = new CapturingLogger<Sparkasse_Camt_StatementFileParser>();
        var file = LoadZip(
            new ZipEntrySpec("forged\r\nline.xml", "<Document xmlns=\"urn:other:ns\"><Whatever/></Document>"),
            new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        var result = new Sparkasse_Camt_StatementFileParser(logger).Parse(file);

        Assert.Single(Assert.Single(result!).Movements);
        var skipEntry = Assert.Single(logger.Entries,
            entry => entry.Level == LogLevel.Information && entry.FormattedMessage.Contains("forged"));
        Assert.DoesNotContain('\r', skipEntry.FormattedMessage);
        Assert.DoesNotContain('\n', skipEntry.FormattedMessage);
    }

    /// <summary>
    /// A booked entry without or with an unparseable <c>BookgDt</c>, without <c>Amt</c> or without a
    /// usable <c>CdtDbtInd</c> is a structural violation that rejects the whole archive
    /// (all-or-nothing - no partial results). Non-schema <c>Amt</c> values count as unparseable as
    /// well: the ISO decimal point is the only separator and the sign belongs to
    /// <c>CdtDbtInd</c>, so a comma (a silent 13900 under a thousands-tolerant parse) and a leading
    /// minus (which <c>DBIT</c> would flip into a credit) are rejected, not reinterpreted.
    /// </summary>
    /// <param name="ntryXml">The malformed <c>Ntry</c> element.</param>
    /// <param name="caseId">The violated-field identifier for readability.</param>
    [Theory]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts></Ntry>", "no-bookgdt")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>kein-datum</Dt></BookgDt></Ntry>", "bad-bookgdt")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt><ValDt><Dt>kein-datum</Dt></ValDt></Ntry>", "bad-valdt")]
    [InlineData("<Ntry><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "no-amt")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">keine-zahl</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "bad-amt")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139,00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "amt-thousands-comma")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">-139.00</Amt><CdtDbtInd>DBIT</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "amt-leading-sign")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139.00</Amt><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "no-cdtdbt")]
    [InlineData("<Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>FUTR</CdtDbtInd><Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry>", "bad-cdtdbt")]
    public void Parse_ShouldReturnNull_ForMalformedBookedEntry(string ntryXml, string caseId)
    {
        _ = caseId;
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: ntryXml)))));

        Assert.Null(result);
    }

    /// <summary>
    /// A structurally invalid <c>Rpt</c> (no <c>Acct/Id</c>) rejects the whole archive - even when a
    /// sibling report would parse fine.
    /// </summary>
    /// <param name="accountXml">The invalid account block.</param>
    /// <param name="caseId">The violation identifier for readability.</param>
    [Theory]
    [InlineData("<Acct></Acct>", "no-id")]
    [InlineData("<Acct><Id></Id></Acct>", "empty-id")]
    public void Parse_ShouldReturnNull_ForReportWithoutAccountId(string accountXml, string caseId)
    {
        _ = caseId;
        var reports = CamtTestData.Report(accountXml: accountXml, ntries: CamtTestData.Ntry())
                    + CamtTestData.Report(ntries: CamtTestData.Ntry());
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(reports))));

        Assert.Null(result);
    }

    /// <summary>
    /// A report without any <c>Acct</c> element rejects the whole archive.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_ForReportWithoutAcct()
    {
        var report = "<Rpt><Id>R1</Id><Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>CRDT</CdtDbtInd>"
                     + "<Sts>BOOK</Sts><BookgDt><Dt>2026-09-01</Dt></BookgDt></Ntry></Rpt>";
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(report))));

        Assert.Null(result);
    }

    /// <summary>
    /// A foreign file type (e.g. the MT940 text file from step 2) is rejected by the type check
    /// before any parsing.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_ForForeignFileType()
    {
        var mt940 = ":20:STARTUMSE\r\n:25:40050150/0454091869\r\n:28C:00000/001\r\n"
                    + ":60F:C260803EUR30653,36\r\n:61:2609020901CR139,00N071NONREF\r\n"
                    + ":62F:C260901EUR30792,36\r\n-\r\n";
        var file = new Sparkasse_MT940_StatementFile(NullLogger<Sparkasse_MT940_StatementFile>.Instance);
        Assert.True(file.Load("umsMT940.TXT", Encoding.UTF8.GetBytes(mt940)));

        Assert.Null(CreateParser().Parse(file));
    }
}
