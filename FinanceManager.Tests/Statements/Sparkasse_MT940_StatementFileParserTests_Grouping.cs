using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the multi-block handling of <see cref="Sparkasse_MT940_StatementFileParser"/>: all
/// <c>:20:</c> day blocks of one file are merged into a single
/// <see cref="FinanceManager.Application.Statements.StatementParseResult"/> preserving file order with a
/// continuous <c>EntryNumber</c>, a deviating <c>:25:</c> in a later block leaves the first value in the
/// header, and blank lines, a trailing <c>-</c> without line break and LF-only line endings are
/// tolerated.
/// </summary>
public sealed class Sparkasse_MT940_StatementFileParserTests_Grouping
{
    private const string AccountIdentification = "40050150/0454091869";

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

    private static string EvidenceFile()
        => "\r\n"
           + Block(tag60: "C260803EUR30653,36", tag61: "2609020901CR139,00N071NONREF", tag62: "C260901EUR30792,36")
           + Block(tag60: "C260901EUR30792,36", tag61: "2610021001CR139,00N071NONREF", tag62: "C261001EUR30931,36")
           + Block(tag60: "C261001EUR30931,36", tag61: "2611031102CR139,00N071NONREF", tag62: "C261102EUR31070,36").TrimEnd();

    private static Sparkasse_MT940_StatementFileParser CreateParser()
        => new(NullLogger<Sparkasse_MT940_StatementFileParser>.Instance);

    private static Sparkasse_MT940_StatementFile LoadFile(string content)
    {
        var file = new Sparkasse_MT940_StatementFile(NullLogger<Sparkasse_MT940_StatementFile>.Instance);
        Assert.True(file.Load("umsMT940.TXT", CreateMt940Bytes(content)), "Sparkasse_MT940_StatementFile should load the MT940 content");
        return file;
    }

    /// <summary>
    /// The evidenced three-day-block export must produce exactly one
    /// <see cref="FinanceManager.Application.Statements.StatementParseResult"/> containing all three
    /// movements - one uploaded export yields one statement draft.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnSingleResult_ForMultipleBlocks()
    {
        var result = CreateParser().Parse(LoadFile(EvidenceFile()));

        var statement = Assert.Single(result!);
        Assert.Equal(3, statement.Movements.Count);
        Assert.Equal(AccountIdentification, statement.Header.AccountNumber);
    }

    /// <summary>
    /// Movements keep their file order across block boundaries and are numbered sequentially starting at
    /// 1 so the draft pipeline can rely on a stable, gapless entry numbering per file.
    /// </summary>
    [Fact]
    public void Parse_ShouldPreserveFileOrder_AndNumberEntries()
    {
        var result = CreateParser().Parse(LoadFile(EvidenceFile()));

        var statement = Assert.Single(result!);
        Assert.Equal(
            new[] { new DateTime(2026, 9, 1), new DateTime(2026, 10, 1), new DateTime(2026, 11, 2) },
            statement.Movements.Select(m => m.BookingDate).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, statement.Movements.Select(m => m.EntryNumber).ToArray());
    }

    /// <summary>
    /// When a later block carries a deviating <c>:25:</c> account identification the documented rule
    /// applies: the first value wins the header, the movements are still merged into the single result.
    /// </summary>
    [Fact]
    public void Parse_ShouldUseFirstTag25_WhenBlocksDiffer()
    {
        var content = Block(tag61: "2609020901C139,00N071NONREF")
            + Block(accountIdentification: "70020270/0001234567", tag61: "2610021001C139,00N071NONREF", tag62: "C261001EUR30931,36");

        var result = CreateParser().Parse(LoadFile(content));

        var statement = Assert.Single(result!);
        Assert.Equal(2, statement.Movements.Count);
        Assert.Equal(AccountIdentification, statement.Header.AccountNumber);
        Assert.Equal("DE60400501500454091869", statement.Header.IBAN);
    }

    /// <summary>
    /// Leading, in-between and inside-block blank lines as well as a closing <c>-</c> without a trailing
    /// line break are tolerated - matching the evidenced export file.
    /// </summary>
    [Fact]
    public void Parse_ShouldTolerateBlankLines_AndTrailingDash()
    {
        var content = "\r\n\r\n"
            + ":20:STARTUMSE\r\n"
            + ":25:" + AccountIdentification + "\r\n"
            + "\r\n"
            + ":28C:00000/001\r\n"
            + ":60F:C260803EUR30653,36\r\n"
            + ":61:2609020901C139,00N071NONREF\r\n"
            + "\r\n"
            + ":86:166?00SONST.GUTSCHRIFT?32Stromberg, Martin\r\n"
            + ":62F:C260901EUR30792,36\r\n"
            + "\r\n"
            + "-";

        var result = CreateParser().Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
    }

    /// <summary>
    /// LF-only line endings (without carriage return) are split identically to CRLF and must produce the
    /// same parse result.
    /// </summary>
    [Fact]
    public void Parse_ShouldTolerateLfOnlyLineEndings()
    {
        var content = "\n"
            + ":20:STARTUMSE\n"
            + ":25:" + AccountIdentification + "\n"
            + ":28C:00000/001\n"
            + ":60F:C260803EUR30653,36\n"
            + ":61:2609020901C139,00N071NONREF\n"
            + ":86:166?00SONST.GUTSCHRIFT?32Stromberg, Martin\n"
            + ":62F:C260901EUR30792,36\n"
            + "-";

        var result = CreateParser().Parse(LoadFile(content));

        var movement = Assert.Single(Assert.Single(result!).Movements);
        Assert.Equal("Stromberg, Martin", movement.Counterparty);
        Assert.Equal(new DateTime(2026, 9, 1), movement.BookingDate);
    }
}
