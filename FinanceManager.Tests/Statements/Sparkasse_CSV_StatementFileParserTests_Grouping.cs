using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers the collective-file (<c>Sammeldatei</c>) handling of <see cref="Sparkasse_CSV_StatementFileParser"/>:
/// data rows are grouped by their <c>Auftragskonto</c> value into one
/// <see cref="FinanceManager.Application.Statements.StatementParseResult"/> per account - preserving file
/// order and assigning a sequential <c>EntryNumber</c> within each result.
/// </summary>
public sealed class Sparkasse_CSV_StatementFileParserTests_Grouping
{
    private const string IbanA = "DE44500105170648489890";
    private const string IbanB = "DE11500105170648489891";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private static byte[] CreateSparkasseCsvBytes(string content, Encoding? encoding = null)
        => (encoding ?? Encoding.UTF8).GetBytes(content);

    private static string Row17(string iban = IbanA, string bookingDate = "02.11.26", string amount = "139,00")
        => $"\"{iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"{amount}\";\"EUR\";\"Umsatz gebucht\";\"\"";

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
    /// A regular export in which every row carries the same <c>Auftragskonto</c> must produce exactly one
    /// <see cref="FinanceManager.Application.Statements.StatementParseResult"/>.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnSingleResult_ForSingleAccount()
    {
        var result = CreateParser().Parse(LoadFile(Csv17(Row17(), Row17(bookingDate: "01.10.26"), Row17(bookingDate: "01.09.26"))));

        var statement = Assert.Single(result!);
        Assert.Equal(3, statement.Movements.Count);
        Assert.Equal(IbanA, statement.Header.IBAN);
    }

    /// <summary>
    /// A collective export whose rows alternate between two <c>Auftragskonto</c> values must be split into
    /// one result per account - regardless of the interleaving - each result carrying its own IBAN header.
    /// </summary>
    [Fact]
    public void Parse_ShouldReturnResultPerAccount_ForSammeldatei()
    {
        var content = Csv17(
            Row17(iban: IbanA, bookingDate: "02.11.26"),
            Row17(iban: IbanB, bookingDate: "02.11.26", amount: "-50,00"),
            Row17(iban: IbanA, bookingDate: "01.10.26"));

        var result = CreateParser().Parse(LoadFile(content));

        Assert.Equal(2, result!.Count);
        var first = result[0];
        var second = result[1];
        Assert.Equal(IbanA, first.Header.IBAN);
        Assert.Equal(IbanA, first.Header.AccountNumber);
        Assert.Equal(2, first.Movements.Count);
        Assert.Equal(IbanB, second.Header.IBAN);
        Assert.Equal(IbanB, second.Header.AccountNumber);
        Assert.Single(second.Movements);
        Assert.Equal(-50.00m, second.Movements.Single().Amount);
    }

    /// <summary>
    /// Movements must keep their file order within each result, numbered sequentially starting at 1 so the
    /// draft pipeline can rely on a stable, gapless entry numbering per account.
    /// </summary>
    [Fact]
    public void Parse_ShouldPreserveFileOrder_AndNumberEntries()
    {
        var content = Csv17(
            Row17(iban: IbanA, bookingDate: "01.09.26"),
            Row17(iban: IbanB, bookingDate: "02.11.26"),
            Row17(iban: IbanA, bookingDate: "01.10.26"),
            Row17(iban: IbanA, bookingDate: "02.11.26"));

        var result = CreateParser().Parse(LoadFile(content));

        var statementA = result![0];
        Assert.Equal(
            new[] { new DateTime(2026, 9, 1), new DateTime(2026, 10, 1), new DateTime(2026, 11, 2) },
            statementA.Movements.Select(m => m.BookingDate).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, statementA.Movements.Select(m => m.EntryNumber).ToArray());
        Assert.Equal(new[] { 1 }, result[1].Movements.Select(m => m.EntryNumber).ToArray());
    }
}
