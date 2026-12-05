using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the field mapping of <see cref="Sparkasse_Camt_StatementFileParser"/>: the
/// <c>Ntry</c> decomposition (booking/value dates, <c>Amt</c> + <c>Ccy</c>, the
/// <c>CdtDbtInd</c> sign), the deterministic subject rule (<c>FI-UMSATZ-ID</c> reference, then
/// <c>AcctSvcrRef</c>), the counterparty choice per booking direction incl. the opposite-party
/// fallback, the optional-block tolerance and the header fields (<c>IBAN</c>,
/// <c>AccountNumber</c>, no <c>BankCode</c>, <c>Bal</c>-derived period) for both evidenced
/// namespace versions.
/// </summary>
public sealed class Sparkasse_Camt_StatementFileParserTests_FieldMapping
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
    /// The evidenced version-2 archive must map every field: booking/value dates, amount and
    /// currency, the <c>FI-UMSATZ-ID</c> subject (preferred over the literal <c>NONREF</c>
    /// servicing reference), the <c>Dbtr/Nm</c> counterparty of the credit and the
    /// <c>SONST.GUTSCHRIFT</c> posting text.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapAllFields_ForV2Evidence()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("2026.09.01.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                balances: CamtTestData.Balances("PRCD", "2026-08-31", "CLBD", "2026-09-01"),
                ntries: CamtTestData.Ntry())))));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 9, 2), movement.ValutaDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal("EUR", movement.CurrencyCode);
        Assert.Equal("2026-09-01-00.04.15.622214", movement.Subject);
        Assert.Equal("Stromberg, Martin", movement.Counterparty);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.False(movement.IsPreview);
        Assert.False(movement.IsError);
        Assert.Equal(1, movement.EntryNumber);
    }

    /// <summary>
    /// The evidenced version-8 archive covers the structural deviations: the wrapped
    /// <c>Sts/Cd</c> status, <c>BICFI</c> agent elements, the <c>Dbtr/Pty/Nm</c> party wrapper, the
    /// <c>BkTxCd/Domn</c> block and the repeated <c>TxDtls/Amt</c> - all handled by the same
    /// LocalName-based code path.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapAllFields_ForV8Evidence()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("2026.09.01.xml",
            CamtTestData.V8Document(CamtTestData.Report(
                balances: CamtTestData.Balances("OPBD", "2026-08-31", "CLBD", "2026-09-01"),
                ntries: CamtTestData.Ntry(v8: true,
                    acctSvcrRef: "2026-09-01-00.04.15.622214",
                    addtl: "SONSTIGE GUTSCHRIFT"))))));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 9, 2), movement.ValutaDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal("EUR", movement.CurrencyCode);
        Assert.Equal("2026-09-01-00.04.15.622214", movement.Subject);
        Assert.Equal("Stromberg, Martin", movement.Counterparty);
        Assert.Equal("SONSTIGE GUTSCHRIFT", movement.PostingDescription);
    }

    /// <summary>
    /// The header carries the account IBAN (doubled as <see cref="StatementHeader.AccountNumber"/>
    /// following the CSV precedent), no bank code (camt.052 transports no BLZ - the servicer's
    /// <c>Othr/Id</c> is a VAT id) and the period from the earliest/latest <c>Bal</c> date.
    /// </summary>
    [Fact]
    public void Parse_ShouldSetHeaderFields_FromAccountAndBalances()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("2026.09.01.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                balances: CamtTestData.Balances("PRCD", "2026-08-31", "CLBD", "2026-09-01"),
                ntries: CamtTestData.Ntry())))));

        var header = Assert.Single(result!).Header;
        Assert.Equal(CamtTestData.Iban, header.IBAN);
        Assert.Equal(CamtTestData.Iban, header.AccountNumber);
        Assert.Null(header.BankCode);
        Assert.Equal(new DateTime(2026, 8, 31), header.PeriodStart);
        Assert.Equal(new DateTime(2026, 9, 1), header.PeriodEnd);
        Assert.Equal(string.Empty, header.Description);
    }

    /// <summary>
    /// <c>CRDT</c> produces a positive amount with the debtor as counterparty; <c>DBIT</c> a
    /// negative amount with the creditor as counterparty.
    /// </summary>
    /// <param name="cdtDbt">The <c>CdtDbtInd</c> value.</param>
    /// <param name="expectedAmount">The expected signed amount.</param>
    /// <param name="expectedCounterparty">The expected counterparty name.</param>
    [Theory]
    [InlineData("CRDT", 139.00, "Stromberg, Martin")]
    [InlineData("DBIT", -139.00, "Martin Stromberg")]
    public void Parse_ShouldApplySignAndCounterpartyPerDirection(string cdtDbt, double expectedAmount, string expectedCounterparty)
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(cdtDbt: cdtDbt))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal((decimal)expectedAmount, movement.Amount);
        Assert.Equal(expectedCounterparty, movement.Counterparty);
    }

    /// <summary>
    /// When the counterparty side of the booking direction is absent (a <c>CRDT</c> without a
    /// <c>Dbtr</c>), the opposite party's name is the documented fallback.
    /// </summary>
    [Fact]
    public void Parse_ShouldFallbackToOppositeParty_WhenCounterpartySideMissing()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(includeDbtr: false))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("Martin Stromberg", movement.Counterparty);
    }

    /// <summary>
    /// Without any related-party name the counterparty stays <see langword="null"/>.
    /// </summary>
    [Fact]
    public void Parse_ShouldLeaveCounterpartyNull_WhenNoPartyNamesExist()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(includeDbtr: false, includeCdtr: false))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Null(movement.Counterparty);
    }

    /// <summary>
    /// The subject rule is deterministic: the <c>Prtry</c> reference typed <c>FI-UMSATZ-ID</c>
    /// wins, otherwise <c>AcctSvcrRef</c> is taken verbatim - including the literal
    /// <c>NONREF</c> - and otherwise the subject stays <see langword="null"/>.
    /// </summary>
    /// <param name="fiUmsatzRef">The proprietary reference text, or <see langword="null"/>.</param>
    /// <param name="acctSvcrRef">The servicing reference text, or <see langword="null"/>.</param>
    /// <param name="expected">The expected subject.</param>
    [Theory]
    [InlineData("2026-09-01-00.04.15.622214", "NONREF", "2026-09-01-00.04.15.622214")]
    [InlineData(null, "NONREF", "NONREF")]
    [InlineData(null, "ANY-REF", "ANY-REF")]
    [InlineData(null, null, null)]
    public void Parse_ShouldApplySubjectFallbackChain(string? fiUmsatzRef, string? acctSvcrRef, string? expected)
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                ntries: CamtTestData.Ntry(fiUmsatzRef: fiUmsatzRef, acctSvcrRef: acctSvcrRef))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(expected, movement.Subject);
    }

    /// <summary>
    /// A missing <c>ValDt</c> falls back to the booking date.
    /// </summary>
    [Fact]
    public void Parse_ShouldFallbackValutaToBookingDate_WhenValDtMissing()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(ntries: CamtTestData.Ntry(valDt: null))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 9, 1), movement.ValutaDate);
    }

    /// <summary>
    /// The currency falls back from <c>Amt/@Ccy</c> to <c>Acct/Ccy</c>; with neither source the
    /// nullable <see cref="StatementMovement.CurrencyCode"/> tolerantly stays <see langword="null"/>.
    /// </summary>
    /// <param name="ccy">The <c>Amt/@Ccy</c> attribute value, or <see langword="null"/>.</param>
    /// <param name="expected">The expected currency code.</param>
    [Theory]
    [InlineData("USD", "USD")]
    [InlineData(null, "EUR")]
    public void Parse_ShouldResolveCurrency_ForCcyFallbacks(string? ccy, string expected)
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                ntries: CamtTestData.Ntry(ccy: ccy))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(expected, movement.CurrencyCode);
    }

    /// <summary>
    /// An <c>Amt</c> without <c>Ccy</c> plus an <c>Acct</c> without <c>Ccy</c> leaves the optional
    /// currency field <see langword="null"/> instead of rejecting the archive.
    /// </summary>
    [Fact]
    public void Parse_ShouldTolerateCompletelyMissingCurrency()
    {
        var account = "<Acct><Id><IBAN>" + CamtTestData.Iban + "</IBAN></Id></Acct>";
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(accountXml: account,
                ntries: CamtTestData.Ntry(ccy: null))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Null(movement.CurrencyCode);
    }

    /// <summary>
    /// Optional blocks are tolerated: an entry stripped of <c>NtryDtls</c> and
    /// <c>AddtlNtryInf</c> still produces a movement with <see langword="null"/> optionals.
    /// </summary>
    [Fact]
    public void Parse_ShouldTolerateMissingOptionalBlocks()
    {
        var result = CreateParser().Parse(LoadZip(new ZipEntrySpec("a.xml",
            CamtTestData.V2Document(CamtTestData.Report(
                ntries: CamtTestData.Ntry(includeTxDtls: false, acctSvcrRef: null, addtl: null))))));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Null(movement.Subject);
        Assert.Null(movement.Counterparty);
        Assert.Null(movement.PostingDescription);
        Assert.Equal(139.00m, movement.Amount);
    }

    /// <summary>
    /// The whole evidenced archive maps to a single result with the three movements in entry order
    /// and continuous one-based <see cref="StatementMovement.EntryNumber"/> values; the period spans
    /// the minimum/maximum <c>Bal</c> dates across all reports.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapEvidenceArchive_ToThreeMovements()
    {
        var file = new Sparkasse_Camt_StatementFile(NullLogger<Sparkasse_Camt_StatementFile>.Instance);
        Assert.True(file.Load("export.zip", CamtTestData.EvidenceArchive(false)));

        var result = CreateParser().Parse(file);

        var statement = Assert.Single(result!);
        Assert.Equal(new[] { 1, 2, 3 }, statement.Movements.Select(m => m.EntryNumber).ToArray());
        Assert.Equal(
            new[] { new DateTime(2026, 9, 1), new DateTime(2026, 10, 1), new DateTime(2026, 11, 2) },
            statement.Movements.Select(m => m.BookingDate).ToArray());
        Assert.Equal(
            new[] { "2026-09-01-00.04.15.622214", "2026-10-01-00.09.15.794691", "2026-10-31-00.10.30.923086" },
            statement.Movements.Select(m => m.Subject).ToArray());
        Assert.Equal(new DateTime(2026, 8, 31), statement.Header.PeriodStart);
        Assert.Equal(new DateTime(2026, 11, 2), statement.Header.PeriodEnd);
    }
}
