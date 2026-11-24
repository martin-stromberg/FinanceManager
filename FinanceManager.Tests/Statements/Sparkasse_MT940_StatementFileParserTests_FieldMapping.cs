using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the field mapping of <see cref="Sparkasse_MT940_StatementFileParser"/>: <c>:61:</c>
/// decomposition (value date, booking date incl. the year rule and the mark/sign semantics with funds
/// codes and reversals), the <c>:86:</c> multiline subfield extraction with byte-identical
/// <see cref="StatementMovement.Subject"/> reconstruction, currency per block, period dates and the
/// <c>:25:</c>-based header fields incl. the mod-97 derived IBAN.
/// </summary>
public sealed class Sparkasse_MT940_StatementFileParserTests_FieldMapping
{
    private const string AccountIdentification = "40050150/0454091869";
    private const string DerivedIban = "DE60400501500454091869";
    private const string SubjectToken = "MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566";

    private const string Tag86Evidence =
        "166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n" +
        "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n" +
        "6608?32Stromberg, Martin";

    private static byte[] CreateMt940Bytes(string content)
        => Encoding.UTF8.GetBytes(content);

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

    private static Sparkasse_MT940_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_MT940_StatementFileParser>.Instance);

    private static Sparkasse_MT940_StatementFile LoadFile(string content)
    {
        var file = new Sparkasse_MT940_StatementFile(NullLogger<Sparkasse_MT940_StatementFile>.Instance);
        Assert.True(file.Load("umsMT940.TXT", CreateMt940Bytes(content)), "Sparkasse_MT940_StatementFile should load the MT940 content");
        return file;
    }

    /// <summary>
    /// The evidenced record shape must map every relevant field onto the movement: booking date from the
    /// <c>MMDD</c> entry date, value date from <c>YYMMDD</c>, a positive amount for the <c>CR</c>
    /// credit-with-funds-code mark, the purpose token byte-identical to the CSV <c>Verwendungszweck</c>,
    /// posting description, counterparty name and the block currency.
    /// </summary>
    [Fact]
    public void Parse_ShouldMapAllFields_ForEvidenceRecord()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: "2611031102CR139,00N071NONREF")));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 11, 2), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 11, 3), movement.ValutaDate);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal(SubjectToken, movement.Subject);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.Equal("Stromberg, Martin", movement.Counterparty);
        Assert.Equal("EUR", movement.CurrencyCode);
    }

    /// <summary>
    /// The <c>:86:</c> tag is wrapped in the middle of subfield tokens (<c>?2</c> + <c>1001</c> =
    /// <c>?21</c> "001"; <c>?31</c> spanning two lines = <c>DE38500105175423366608</c>): continuation
    /// lines must be joined without a separator so the subject is reconstructed byte-identically and the
    /// subfield values are complete.
    /// </summary>
    [Fact]
    public void Parse_ShouldReconstructWrappedSubfields()
    {
        var result = CreateParser().Parse(LoadFile(Block()));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(SubjectToken, movement.Subject);
        Assert.Equal("Stromberg, Martin", movement.Counterparty);

        var joinedContent =
            "166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2" +
            "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336" +
            "6608?32Stromberg, Martin";
        var remittance = SparkasseMt940Format.ParseTag86(joinedContent);
        Assert.Equal("166", remittance.TransactionCode);
        Assert.Equal("DE38500105175423366608", remittance.CounterpartyAccount);
        Assert.Equal("INGDDEFFXXX", remittance.CounterpartyBic);
    }

    /// <summary>
    /// The header must carry the raw <c>:25:</c> account identification, the bank code part before
    /// <c>/</c> and the German IBAN derived via the mod-97 procedure (verified example
    /// <c>40050150/0454091869</c> → <c>DE60400501500454091869</c>).
    /// </summary>
    [Fact]
    public void Parse_ShouldSetHeaderFields_FromTag25()
    {
        var result = CreateParser().Parse(LoadFile(Block()));

        var header = Assert.Single(result!).Header;
        Assert.Equal(AccountIdentification, header.AccountNumber);
        Assert.Equal("40050150", header.BankCode);
        Assert.Equal(DerivedIban, header.IBAN);
    }

    /// <summary>
    /// <c>C</c> marks produce positive amounts (credit), <c>D</c> marks negative amounts (debit).
    /// </summary>
    /// <param name="mark">The debit/credit mark inside the <c>:61:</c> content.</param>
    /// <param name="expectedAmount">The expected signed amount.</param>
    [Theory]
    [InlineData("C", 139.00)]
    [InlineData("D", -139.00)]
    public void Parse_ShouldApplyDebitCreditSign(string mark, double expectedAmount)
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: $"2609020901{mark}139,00N071NONREF")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal((decimal)expectedAmount, movement.Amount);
    }

    /// <summary>
    /// Reversal marks flip the sign: <c>RC</c> reverses a credit into a debit (negative), <c>RD</c>
    /// reverses a debit into a credit (positive) - the documented standard MT940 semantics.
    /// </summary>
    /// <param name="mark">The reversal mark inside the <c>:61:</c> content.</param>
    /// <param name="expectedAmount">The expected signed amount.</param>
    [Theory]
    [InlineData("RC", -139.00)]
    [InlineData("RD", 139.00)]
    public void Parse_ShouldApplyReversalSign_ForRcRd(string mark, double expectedAmount)
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: $"2609020901{mark}139,00N071NONREF")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal((decimal)expectedAmount, movement.Amount);
    }

    /// <summary>
    /// A letter directly after a <c>C</c>/<c>D</c> mark is the optional funds code - not a reversal mark:
    /// <c>CR</c>/<c>CM</c> stay credits and <c>DR</c> stays a debit. Two-letter marks are only evaluated
    /// for <c>R</c>/<c>E</c> prefixes.
    /// </summary>
    /// <param name="markAndFundsCode">The mark plus optional funds code inside the <c>:61:</c> content.</param>
    /// <param name="expectedAmount">The expected signed amount.</param>
    [Theory]
    [InlineData("CR", 139.00)]
    [InlineData("CM", 139.00)]
    [InlineData("DR", -139.00)]
    public void Parse_ShouldDistinguishFundsCode_FromReversalMark(string markAndFundsCode, double expectedAmount)
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: $"2609020901{markAndFundsCode}139,00N071NONREF")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal((decimal)expectedAmount, movement.Amount);
    }

    /// <summary>
    /// The <c>MMDD</c> entry date carries no year: it defaults to the value date's year and only rolls
    /// back to the previous year when the booking month/day exceeds the value date's month/day (booking
    /// in December, value date in January).
    /// </summary>
    /// <param name="tag61">The complete <c>:61:</c> tag content.</param>
    /// <param name="expectedYear">Expected booking year.</param>
    /// <param name="expectedMonth">Expected booking month.</param>
    /// <param name="expectedDay">Expected booking day.</param>
    [Theory]
    [InlineData("2611031102C139,00N071NONREF", 2026, 11, 2)]
    [InlineData("2601031231C139,00N071NONREF", 2025, 12, 31)]
    public void Parse_ShouldDeriveBookingYear_FromValuta(string tag61, int expectedYear, int expectedMonth, int expectedDay)
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: tag61)));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(expectedYear, expectedMonth, expectedDay), movement.BookingDate);
    }

    /// <summary>
    /// Without the optional <c>MMDD</c> entry date the booking date falls back to the value date.
    /// </summary>
    [Fact]
    public void Parse_ShouldFallbackBookingDateToValuta_WhenMmddMissing()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: "260902C139,00N071NONREF")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 9, 2), movement.BookingDate);
        Assert.Equal(new DateTime(2026, 9, 2), movement.ValutaDate);
    }

    /// <summary>
    /// Each movement carries the currency of its own block's <c>:60:</c> tag, so a multi-currency export
    /// keeps the per-block assignment.
    /// </summary>
    [Fact]
    public void Parse_ShouldUseBlockCurrency()
    {
        var content = Block(tag60: "C260803EUR30653,36", tag61: "2609020901C139,00N071NONREF")
            + Block(tag60: "C260901USD30792,36", tag61: "2610021001C139,00N071NONREF");

        var result = CreateParser().Parse(LoadFile(content));

        var movements = Assert.Single(result!).Movements;
        Assert.Equal(new[] { "EUR", "USD" }, movements.Select(m => m.CurrencyCode).ToArray());
    }

    /// <summary>
    /// <c>?34</c> is appended to the <c>?00</c> posting description separated by a single space, and
    /// <c>?33</c> continues the <c>?32</c> counterparty name without a separator.
    /// </summary>
    [Fact]
    public void Parse_ShouldAppendTag34ToPostingDescription_AndTag33ToCounterparty()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag86: "166?00ÜBERWEISUNG?34Auftragsart?32Muster?33person")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("ÜBERWEISUNG Auftragsart", movement.PostingDescription);
        Assert.Equal("Musterperson", movement.Counterparty);
    }

    /// <summary>
    /// The period dates of the statement header come from the first <c>:60:</c> and the last <c>:62:</c>
    /// balance tag of the file.
    /// </summary>
    [Fact]
    public void Parse_ShouldSetPeriodStartEnd_FromBalanceTags()
    {
        var content = Block(tag60: "C260803EUR30653,36", tag61: "2609020901C139,00N071NONREF")
            + Block(tag60: "C260901EUR30792,36", tag61: "2610021001C139,00N071NONREF", tag62: "C261001EUR30931,36");

        var result = CreateParser().Parse(LoadFile(content));

        var header = Assert.Single(result!).Header;
        Assert.Equal(new DateTime(2026, 8, 3), header.PeriodStart);
        Assert.Equal(new DateTime(2026, 10, 1), header.PeriodEnd);
    }

    /// <summary>
    /// The SWIFT tag structure is an ASCII domain: a line starting with <c>:</c> plus non-ASCII digits
    /// or a non-ASCII tag letter is a continuation line, not a new tag.
    /// </summary>
    [Fact]
    public void IsTagLine_ShouldRejectNonAsciiTagCharacters()
    {
        Assert.False(SparkasseMt940Format.IsTagLine(":١٢:content"));
        Assert.False(SparkasseMt940Format.IsTagLine(":12Ü:content"));
        Assert.True(SparkasseMt940Format.IsTagLine(":86:content"));
    }

    /// <summary>
    /// A <c>?</c> followed by a non-ASCII digit (e.g. the Arabic-Indic digit <c>١</c>) cannot open a
    /// <c>?NN</c> subfield boundary and stays part of the running segment value.
    /// </summary>
    [Fact]
    public void ParseTag86_ShouldNotTreatUnicodeDigit_AsSubfieldBoundary()
    {
        var remittance = SparkasseMt940Format.ParseTag86("166?20ABC?١2DEF");

        Assert.Equal("ABC?١2DEF", remittance.Subject);
    }

    /// <summary>
    /// A trailing <c>?</c> or <c>?N</c> fragment that cannot open a new subfield is discarded instead
    /// of polluting the last field value - keeping the subject clean for the byte-exact duplicate
    /// detection.
    /// </summary>
    [Fact]
    public void ParseTag86_ShouldDropTrailingQuestionMarkFragment()
    {
        Assert.Equal("Müller", SparkasseMt940Format.ParseTag86("166?32Müller?").Counterparty);
        Assert.Equal("Müller", SparkasseMt940Format.ParseTag86("166?32Müller?4").Counterparty);
        Assert.Equal("ABC", SparkasseMt940Format.ParseTag86("166?20ABC?4").Subject);
    }

    /// <summary>
    /// End to end: a truncated trailing <c>?</c> fragment inside the <c>:86:</c> content must not leak
    /// into <see cref="StatementMovement.Subject"/> or <see cref="StatementMovement.Counterparty"/>.
    /// </summary>
    [Fact]
    public void Parse_ShouldNotAppendTrailingQuestionFragment_ToMovement()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag86: "166?20ABC?32Müller?")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("ABC", movement.Subject);
        Assert.Equal("Müller", movement.Counterparty);
    }
}
