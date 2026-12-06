using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the grouping of <see cref="Sparkasse_Camt_StatementFileParser"/>: the archive is the
/// processing unit whose reports merge into one <see cref="FinanceManager.Application.Statements.StatementParseResult"/>
/// per account (<c>Acct/Id/IBAN</c>, with the <c>Othr/Id</c> fallback) in order of first
/// appearance, movements keep the entry/document order and <c>EntryNumber</c> is one-based per
/// result.
/// </summary>
public sealed class Sparkasse_Camt_StatementFileParserTests_Grouping
{
    private const string SecondIban = "DE44500105170648489890";

    private static Sparkasse_Camt_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_Camt_StatementFileParser>.Instance);

    private static Sparkasse_Camt_StatementFile LoadZip(params ZipEntrySpec[] entries)
    {
        var file = new Sparkasse_Camt_StatementFile(NullLogger<Sparkasse_Camt_StatementFile>.Instance);
        Assert.True(file.Load("export.zip", CamtTestData.CreateZip(entries)), "Sparkasse_Camt_StatementFile should load the archive");
        return file;
    }

    /// <summary>
    /// Three reports carrying the same IBAN merge into a single result whose movements keep the
    /// archive entry order - the evidenced one-document-per-booking-day shape.
    /// </summary>
    [Fact]
    public void Parse_ShouldMergeReportsOfSameIban_InEntryOrder()
    {
        var file = LoadZip(new ZipEntrySpec("2026.09.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(bookingDate: "2026-09-01", fiUmsatzRef: "ref-1")))),
            new ZipEntrySpec("2026.10.01.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(bookingDate: "2026-10-01", fiUmsatzRef: "ref-2")))),
            new ZipEntrySpec("2026.11.02.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(bookingDate: "2026-11-02", fiUmsatzRef: "ref-3")))));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Equal(CamtTestData.Iban, statement.Header.IBAN);
        Assert.Equal(new[] { "ref-1", "ref-2", "ref-3" }, statement.Movements.Select(m => m.Subject).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, statement.Movements.Select(m => m.EntryNumber).ToArray());
    }

    /// <summary>
    /// Several reports of one account inside a single document (paginated export) merge the same
    /// way as reports across entries.
    /// </summary>
    [Fact]
    public void Parse_ShouldMergeMultipleReports_InOneDocument()
    {
        var reports = CamtTestData.Report(ntries: CamtTestData.Ntry(bookingDate: "2026-09-01", fiUmsatzRef: "ref-1"))
                    + CamtTestData.Report(ntries: CamtTestData.Ntry(bookingDate: "2026-09-02", fiUmsatzRef: "ref-2"));
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(reports)));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Equal(2, statement.Movements.Count);
    }

    /// <summary>
    /// Reports with different IBANs produce one result per account in order of first appearance -
    /// even when the accounts alternate across archive entries.
    /// </summary>
    [Fact]
    public void Parse_ShouldGroupByIban_InFirstAppearanceOrder()
    {
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(
                accountXml: CamtTestData.IbanAccount(SecondIban),
                ntries: CamtTestData.Ntry(fiUmsatzRef: "other-1")))),
            new ZipEntrySpec("b.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(fiUmsatzRef: "main-1")))),
            new ZipEntrySpec("c.xml", CamtTestData.V2Document(CamtTestData.Report(
                accountXml: CamtTestData.IbanAccount(SecondIban),
                ntries: CamtTestData.Ntry(fiUmsatzRef: "other-2")))));

        var result = CreateParser().Parse(file);

        Assert.Equal(2, result!.Count);
        Assert.Equal(SecondIban, result[0].Header.IBAN);
        Assert.Equal(new[] { "other-1", "other-2" }, result[0].Movements.Select(m => m.Subject).ToArray());
        Assert.Equal(CamtTestData.Iban, result[1].Header.IBAN);
        Assert.Equal(new[] { "main-1" }, result[1].Movements.Select(m => m.Subject).ToArray());
    }

    /// <summary>
    /// Each result numbers its own movements one-based.
    /// </summary>
    [Fact]
    public void Parse_ShouldNumberEntriesPerResult()
    {
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(
                accountXml: CamtTestData.IbanAccount(SecondIban),
                ntries: CamtTestData.Ntry(fiUmsatzRef: "x") + CamtTestData.Ntry(fiUmsatzRef: "y")))),
            new ZipEntrySpec("b.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(fiUmsatzRef: "z")))));

        var result = CreateParser().Parse(file);

        Assert.Equal(new[] { 1, 2 }, result![0].Movements.Select(m => m.EntryNumber).ToArray());
        Assert.Equal(new[] { 1 }, result[1].Movements.Select(m => m.EntryNumber).ToArray());
    }

    /// <summary>
    /// A report whose account carries no IBAN but an <c>Othr/Id</c> groups under that identifier:
    /// the header IBAN stays <see langword="null"/> (the assignment dialog takes over) and the
    /// account number is the <c>Othr/Id</c> value.
    /// </summary>
    [Fact]
    public void Parse_ShouldGroupByOtherId_WhenIbanMissing()
    {
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(
            accountXml: CamtTestData.OtherAccount("0454091869"),
            ntries: CamtTestData.Ntry()))));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Null(statement.Header.IBAN);
        Assert.Equal("0454091869", statement.Header.AccountNumber);
        Assert.Single(statement.Movements);
    }

    /// <summary>
    /// A present-but-empty or whitespace-only <c>IBAN</c> element counts as absent: the
    /// <c>Othr/Id</c> fallback still groups the report under that identifier and the header IBAN
    /// stays <see langword="null"/>.
    /// </summary>
    /// <param name="ibanXml">The <c>IBAN</c> element with a missing or whitespace-only value.</param>
    [Theory]
    [InlineData("<IBAN></IBAN>")]
    [InlineData("<IBAN> </IBAN>")]
    public void Parse_ShouldGroupByOtherId_WhenIbanEmpty(string ibanXml)
    {
        var account = "<Acct><Id>" + ibanXml + "<Othr><Id>KTO123</Id></Othr></Id><Ccy>EUR</Ccy></Acct>";
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(
            accountXml: account,
            ntries: CamtTestData.Ntry()))));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Null(statement.Header.IBAN);
        Assert.Equal("KTO123", statement.Header.AccountNumber);
        Assert.Single(statement.Movements);
    }

    /// <summary>
    /// A report with only non-booked entries does not produce a result of its own; the booked
    /// movements of the sibling account still land in their own result.
    /// </summary>
    [Fact]
    public void Parse_ShouldSkipAccountWithoutBookedMovements()
    {
        var file = LoadZip(new ZipEntrySpec("a.xml", CamtTestData.V2Document(CamtTestData.Report(
                accountXml: CamtTestData.IbanAccount(SecondIban),
                ntries: CamtTestData.Ntry(status: "PDNG")))),
            new ZipEntrySpec("b.xml", CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry()))));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Equal(CamtTestData.Iban, statement.Header.IBAN);
    }
}
