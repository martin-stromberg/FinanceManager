using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the filtering and error semantics of <see cref="Sparkasse_MT940_StatementFileParser"/>:
/// <c>EC</c>/<c>ED</c> marks and non-<c>N</c> transaction codes are skipped, balance and meta tags
/// produce no entries, missing optional <c>:86:</c> subfields are tolerated - and every structural
/// violation (foreign file type, malformed <c>:61:</c>, content outside any tag, no movements at all)
/// yields <see langword="null"/> - never an exception or a partial result.
/// </summary>
public sealed class Sparkasse_MT940_StatementFileParserTests_Filtering
{
    private const string AccountIdentification = "40050150/0454091869";

    private sealed class FakeLineStatementFile : IStatementFile
    {
        private readonly IReadOnlyList<string> _lines;
        public FakeLineStatementFile(string fileName, IReadOnlyList<string> lines) { FileName = fileName; _lines = lines; }
        public string FileName { get; }
        public bool Load(string fileName, byte[] fileBytes) => true;
        public IEnumerable<string> ReadContent() => _lines;
    }

    private static byte[] CreateMt940Bytes(string content)
        => Encoding.UTF8.GetBytes(content);

    private static string Block(
        string accountIdentification = AccountIdentification,
        string tag60 = "C260803EUR30653,36",
        string? tag61 = "2609020901CR139,00N071NONREF",
        string? tag86 = "166?00SONST.GUTSCHRIFT?32Stromberg, Martin",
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
    /// <c>EC</c>/<c>ED</c> (expected/vorgemerkt) marks carry no booked movement: the line is parsed but
    /// produces no entry, while a normal <c>C</c> line in the same file still does.
    /// </summary>
    /// <param name="mark">The expected mark inside the skipped <c>:61:</c> content.</param>
    [Theory]
    [InlineData("EC")]
    [InlineData("ED")]
    public void Parse_ShouldSkipTag61_WhenExpectedMark(string mark)
    {
        var content = Block(tag61: $"2609020901{mark}139,00N071NONREF")
            + Block(tag61: "2610021001C139,00N071NONREF", tag62: "C261001EUR30931,36");

        var result = CreateParser().Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 10, 1), movement.BookingDate);
    }

    /// <summary>
    /// Transaction codes without the <c>N</c> prefix (e.g. <c>S</c> SWIFT transfers, <c>F</c> first
    /// advice) carry no booked movement and are skipped.
    /// </summary>
    /// <param name="transactionCode">The four-character transaction code inside the <c>:61:</c> content.</param>
    [Theory]
    [InlineData("S101")]
    [InlineData("FMSC")]
    public void Parse_ShouldSkipTag61_WhenNonNCode(string transactionCode)
    {
        var content = Block(tag61: $"2609020901C139,00{transactionCode}NONREF")
            + Block(tag61: "2610021001C139,00N071NONREF", tag62: "C261001EUR30931,36");

        var result = CreateParser().Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 10, 1), movement.BookingDate);
    }

    /// <summary>
    /// A <c>:61:</c> line without a following <c>:86:</c> tag still produces a movement - with an empty
    /// subject and no counterparty/posting description instead of being discarded.
    /// </summary>
    [Fact]
    public void Parse_ShouldProduceMovement_WhenTag86Missing()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag86: null)));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(139.00m, movement.Amount);
        Assert.Equal(string.Empty, movement.Subject);
        Assert.Null(movement.Counterparty);
        Assert.Null(movement.PostingDescription);
    }

    /// <summary>
    /// An <c>:86:</c> tag reduced to <c>?00</c> (no counterparty fields, no <c>?2x</c> purpose fields)
    /// must not drop the movement - it is produced with the available information.
    /// </summary>
    [Fact]
    public void Parse_ShouldProduceMovement_WhenOptional86SubfieldsMissing()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag86: "166?00SONST.GUTSCHRIFT")));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("SONST.GUTSCHRIFT", movement.PostingDescription);
        Assert.Equal(string.Empty, movement.Subject);
        Assert.Null(movement.Counterparty);
    }

    /// <summary>
    /// Balance and meta tags (<c>:20:</c>, <c>:25:</c>, <c>:28C:</c>, <c>:60F:</c>, <c>:62F:</c>) produce
    /// no entries: a block containing only salden contributes nothing to the movements.
    /// </summary>
    [Fact]
    public void Parse_ShouldNotProduceEntries_ForBalanceAndMetaTags()
    {
        var content = Block(tag61: "2609020901C139,00N071NONREF")
            + Block(tag61: null, tag86: null, tag62: "C261001EUR30931,36");

        var result = CreateParser().Parse(LoadFile(content));

        var statement = Assert.Single(result!);
        var movement = Assert.Single(statement.Movements);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
    }

    /// <summary>
    /// A structurally malformed <c>:61:</c> line (invalid value date, partial or invalid entry date,
    /// missing/unknown mark, missing decimal comma, missing transaction code, non-ASCII characters in
    /// the funds or transaction code positions) marks the file as damaged and must yield
    /// <see langword="null"/> - the all-or-nothing rule.
    /// </summary>
    /// <param name="tag61">The malformed <c>:61:</c> tag content.</param>
    [Theory]
    [InlineData("ABCDEF0901C139,00N071NONREF")]
    [InlineData("2613320901C139,00N071NONREF")]
    [InlineData("2609021C139,00N071NONREF")]
    [InlineData("2609021332C139,00N071NONREF")]
    [InlineData("2609020901X139,00N071NONREF")]
    [InlineData("2609020901139,00N071NONREF")]
    [InlineData("2609020901C13900N071NONREF")]
    [InlineData("2609020901C139,00")]
    [InlineData("2609020901C")]
    [InlineData("2609020901CÄ139,00N071NONREF")]
    [InlineData("2609020901C139,00N07ÄNONREF")]
    public void Parse_ShouldReturnNull_WhenTag61Malformed(string tag61)
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: tag61)));

        Assert.Null(result);
    }

    /// <summary>
    /// A file without a single booked movement (salden only) returns <see langword="null"/> rather than
    /// an empty result - the "no usable content means not parseable" convention.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_WhenNoMovements()
    {
        var result = CreateParser().Parse(LoadFile(Block(tag61: null, tag86: null)));

        Assert.Null(result);
    }

    /// <summary>
    /// A statement file of any other type must be declined with <see langword="null"/> so the parser
    /// probe loop in the pipeline can continue with the next parser.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_ForForeignStatementFileType()
    {
        var fakeFile = new FakeLineStatementFile("foreign.txt", new[] { ":20:STARTUMSE" });

        var result = CreateParser().Parse(fakeFile);

        Assert.Null(result);
    }

    /// <summary>
    /// Content outside any tag (a free line after a block terminator) is a structural violation and
    /// rejects the file.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnNull_WhenStructureBroken()
    {
        var content = Block() + "freie Zeile ohne Tag\r\n" + Block();

        var result = CreateParser().Parse(LoadFile(content));

        Assert.Null(result);
    }

    /// <summary>
    /// An <c>:86:</c> standing after a balance tag must not attach to the last <c>:61:</c> of the
    /// block - the binding is strictly "directly after :61:". The orphan remittance tag is ignored
    /// with a warning and the movement keeps its <c>:61:</c>-only fields.
    /// </summary>
    /// <param name="balanceTagLine">The balance tag line separating <c>:61:</c> and <c>:86:</c>.</param>
    [Theory]
    [InlineData(":62F:C260901EUR30792,36")]
    [InlineData(":62M:C260901EUR30792,36")]
    [InlineData(":64:C260901EUR30792,36")]
    [InlineData(":65:C260901EUR30792,36")]
    [InlineData(":60F:C260901EUR30792,36")]
    [InlineData(":60M:C260901EUR30792,36")]
    public void Parse_ShouldIgnoreTag86_WhenBalanceTagSeparatesItFromTag61(string balanceTagLine)
    {
        var logger = new CapturingLogger<Sparkasse_MT940_StatementFileParser>();
        var content =
            ":20:STARTUMSE\r\n" +
            ":25:" + AccountIdentification + "\r\n" +
            ":60F:C260803EUR30653,36\r\n" +
            ":61:2609020901C139,00N071NONREF\r\n" +
            balanceTagLine + "\r\n" +
            ":86:166?00SONST.GUTSCHRIFT?20SUBJECT?32Stromberg, Martin\r\n" +
            "-";

        var result = new Sparkasse_MT940_StatementFileParser(logger).Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(string.Empty, movement.Subject);
        Assert.Null(movement.Counterparty);
        Assert.Null(movement.PostingDescription);
        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Warning && entry.FormattedMessage.Contains(":86:"));
    }

    /// <summary>
    /// When the <c>:86:</c> follows a <c>:61:</c> that was parsed but skipped (non-<c>N</c>
    /// transaction code or an <c>EC</c>/<c>ED</c> mark), the warning names the actual skip reason
    /// instead of claiming that no <c>:61:</c> existed in the block.
    /// </summary>
    [Fact]
    public void Parse_ShouldLogSkippedTag61Reason_WhenTag86FollowsSkippedTag61()
    {
        var logger = new CapturingLogger<Sparkasse_MT940_StatementFileParser>();
        var content = Block(tag61: "2609020901C139,00S101NONREF")
            + Block(tag61: "2610021001C139,00N071NONREF", tag62: "C261001EUR30931,36");

        var result = new Sparkasse_MT940_StatementFileParser(logger).Parse(LoadFile(content));

        Assert.Single(Assert.Single(result!).Movements);
        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Warning
            && entry.FormattedMessage.Contains(":86:")
            && entry.FormattedMessage.Contains("skipped")
            && entry.FormattedMessage.Contains("S101"));
    }
}
