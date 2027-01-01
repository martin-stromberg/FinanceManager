using System.Data.Common;
using System.Globalization;
using FinanceManager.Domain.Postings;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Reads the account-related raw values (balance, bank postings, bank posting aggregates) as text
/// and parses every value individually. SQLite stores GUIDs, decimals and dates written by EF Core
/// as TEXT; a single corrupt value therefore becomes documented evidence instead of failing the
/// whole read. Unreadable values are never represented as zero. Shared by the baseline capture,
/// the reconciliation correction and the read-only integrity check.
/// </summary>
internal static class SqliteAccountRawReader
{
    /// <summary>
    /// The stored value of <see cref="PostingKind.Bank"/> in the <c>Kind</c> column of the
    /// <c>Postings</c> and <c>PostingAggregates</c> tables. Centralized here because the raw
    /// corruption-tolerant reads cannot use a parameterized enum comparison: every raw statement
    /// of the account integrity services must filter exactly this value and must never copy the
    /// bare number. The value is a compile-time constant of the enum itself.
    /// </summary>
    /// <remarks>Der konstante Enum-Wert wird numerisch als <c>int</c> in der Datenbank gespeichert. <![CDATA[<param name="int">Numerischer Enum-Wert in der Datenbank.</param>]]></remarks>
    /// <value>Numerischer Datenbankwert der Bankbuchungsart.</value>
    internal const int BankPostingKindValue = (int)PostingKind.Bank;

    /// <summary>
    /// Formats a GUID the way EF Core stores it in SQLite: upper-case text.
    /// </summary>
    /// <param name="id">The GUID to format.</param>
    /// <returns>The upper-case text representation.</returns>
    internal static string GuidText(Guid id) => id.ToString().ToUpperInvariant();

    /// <summary>
    /// Fast-path parse for the exact TEXT format EF Core writes for DateTime values in SQLite
    /// ("yyyy-MM-dd HH:mm:ss" with optional fractional seconds of up to 7 digits). The general
    /// <see cref="DateTime.TryParse(string, IFormatProvider, DateTimeStyles, out DateTime)"/> costs
    /// microseconds per call because it probes many formats; on a scan of tens of thousands of rows
    /// per monitor pass that parsing dominates the CPU the scan chain takes away from interactive
    /// work. The fast path only accepts the exact canonical shape and yields exactly the same
    /// unspecified-kind value the general parse produces for it; every other input — corrupt or
    /// merely unusual — falls back to the general parse, so the corruption-tolerant semantics never
    /// change, only the cost of the healthy path.
    /// </summary>
    /// <param name="text">Raw text value.</param>
    /// <param name="value">Parsed value when true is returned.</param>
    /// <returns>True when the text matched the canonical EF format exactly.</returns>
    internal static bool TryParseEfDateTimeFast(string? text, out DateTime value)
    {
        value = default;
        if (text == null || text.Length < 19)
        {
            return false;
        }
        // positions: 0123456789012345678  "yyyy-MM-dd HH:mm:ss" then optional ".fffffff"
        if (text[4] != '-' || text[7] != '-' || text[10] != ' ' || text[13] != ':' || text[16] != ':')
        {
            return false;
        }
        static int Digit(string s, int i) => s[i] - '0';
        for (var i = 0; i < 19; i++)
        {
            if (i == 4 || i == 7 || i == 10 || i == 13 || i == 16)
            {
                continue;
            }
            if (text[i] < '0' || text[i] > '9')
            {
                return false;
            }
        }
        var year = Digit(text, 0) * 1000 + Digit(text, 1) * 100 + Digit(text, 2) * 10 + Digit(text, 3);
        var month = Digit(text, 5) * 10 + Digit(text, 6);
        var day = Digit(text, 8) * 10 + Digit(text, 9);
        var hour = Digit(text, 11) * 10 + Digit(text, 12);
        var minute = Digit(text, 14) * 10 + Digit(text, 15);
        var second = Digit(text, 17) * 10 + Digit(text, 18);
        var ticks = 0L;
        if (text.Length > 19)
        {
            if (text[19] != '.')
            {
                return false;
            }
            var fracDigits = text.Length - 20;
            if (fracDigits < 1 || fracDigits > 7)
            {
                return false;
            }
            var scale = 1_000_000L;
            for (var i = 20; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                {
                    return false;
                }
                ticks += Digit(text, i) * scale;
                scale /= 10;
            }
        }
        if (month < 1 || month > 12 || day < 1 || day > 31 || hour > 23 || minute > 59 || second > 59)
        {
            return false;
        }
        try
        {
            value = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified).AddTicks(ticks);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>
    /// Parses a raw date text exactly like the scan paths need it: canonical EF format on the fast
    /// path, general invariant roundtrip parse as the unchanged fallback for everything else.
    /// </summary>
    /// <param name="raw">Raw text, possibly null.</param>
    /// <param name="value">Parsed value when true is returned.</param>
    /// <returns>True when the value could be parsed.</returns>
    internal static bool TryParseDateTimeRaw(string? raw, out DateTime value)
    {
        if (TryParseEfDateTimeFast(raw, out value))
        {
            return true;
        }
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
    }

    /// <summary>
    /// Adds a parameter to a raw command.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="name">Parameter name including prefix.</param>
    /// <param name="value">Parameter value.</param>
    internal static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }

    /// <summary>
    /// Raw account row projection: the name snapshot and the unparsed balance text.
    /// </summary>
    /// <param name="Name">Account name.</param>
    /// <param name="BalanceRaw">Raw text of the carried-forward balance; null when the column is null.</param>
    /// <value>Rohprojektion der Kontenzeile mit unparsem Saldo.</value>
    internal readonly record struct AccountRow(string Name, string? BalanceRaw);

    /// <summary>
    /// Reads name and raw balance text of one account.
    /// </summary>
    /// <param name="conn">Open connection.</param>
    /// <param name="tx">Enclosing transaction, if any.</param>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The row, or null when the account does not exist.</returns>
    internal static async Task<AccountRow?> ReadAccountAsync(DbConnection conn, DbTransaction? tx, Guid accountId, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT Name, CurrentBalance FROM Accounts WHERE Id = $id";
        AddParam(cmd, "$id", GuidText(accountId));
        using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            return null;
        }
        var name = reader.IsDBNull(0) ? null : Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
        var balanceRaw = reader.IsDBNull(1) ? null : Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture);
        if (name == null)
        {
            return null;
        }
        return new AccountRow(name, balanceRaw);
    }

    /// <summary>
    /// Result of the posting read: the parseable bank postings and whether at least one posting
    /// row was unreadable (amount or booking date).
    /// </summary>
    internal sealed class PostingReadResult
    {
        /// <summary>Parseable bank postings of the account.</summary>
        /// <value>Liste der erfolgreich interpretierten Bankbuchungen.</value>
        public List<AccountIntegrityComparer.PostingRow> Postings { get; } = new();

        /// <summary>True when at least one posting row could not be parsed.</summary>
        public bool HasUnreadable { get; set; }
    }

    /// <summary>
    /// Reads all bank postings of one account as raw values.
    /// </summary>
    /// <param name="conn">Open connection.</param>
    /// <param name="tx">Enclosing transaction, if any.</param>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="pacingBatchRows">When positive, the stream pauses cooperatively after every batch
    /// of this many rows. The pause lowers the duty cycle of the scan monolith so concurrent
    /// interactive work interleaves; it never changes what is read. Because the pause stretches the
    /// enclosing transaction, it is strictly reserved for scan paths that only ever run inside a
    /// deferred read-only transaction — never inside a write transaction.</param>
    /// <param name="pacingBatchDelayMilliseconds">Delay per pacing batch; ignored when
    /// <paramref name="pacingBatchRows"/> is zero.</param>
    /// <returns>The parseable postings and the unreadable flag.</returns>
    internal static async Task<PostingReadResult> ReadPostingsAsync(DbConnection conn, DbTransaction? tx, Guid accountId, CancellationToken ct, int pacingBatchRows = 0, int pacingBatchDelayMilliseconds = 0)
    {
        var result = new PostingReadResult();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT BookingDate, ValutaDate, Amount FROM Postings WHERE Kind = {BankPostingKindValue} AND AccountId = $id";
        AddParam(cmd, "$id", GuidText(accountId));
        var rowsSincePause = 0;
        using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            if (pacingBatchRows > 0 && ++rowsSincePause >= pacingBatchRows)
            {
                rowsSincePause = 0;
                await Task.Delay(TimeSpan.FromMilliseconds(pacingBatchDelayMilliseconds), ct).ConfigureAwait(false);
            }
            var bookingRaw = reader.IsDBNull(0) ? null : Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
            var valutaRaw = reader.IsDBNull(1) ? null : Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture);
            var amountRaw = reader.IsDBNull(2) ? null : Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture);
            var bookingOk = TryParseDateTimeRaw(bookingRaw, out var booking);
            var valutaOk = TryParseDateTimeRaw(valutaRaw, out var valuta);
            var amountOk = decimal.TryParse(amountRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);
            if (!bookingOk || !amountOk)
            {
                result.HasUnreadable = true;
                continue;
            }
            result.Postings.Add(new AccountIntegrityComparer.PostingRow(booking, valutaOk ? valuta : DateTime.MinValue, amount));
        }
        return result;
    }

    /// <summary>
    /// Evidence of one aggregate row whose value, period, date kind or row identity could not be
    /// parsed. A row with an unreadable identity (<see cref="RowIdUnreadable"/>) must never enter
    /// an id-based correction: no UPDATE or DELETE can target it reliably, so it is a database
    /// damage finding (E5) instead of a repairable unreadable value.
    /// </summary>
    /// <param name="DateKind">Parsed date kind, if possible.</param>
    /// <param name="Period">Parsed period, if possible.</param>
    /// <param name="PeriodStart">Parsed period start, if possible.</param>
    /// <param name="RawValue">Raw text of the defect field.</param>
    /// <param name="RowId">Row identifier; <see cref="Guid.Empty"/> when the identity itself is unreadable.</param>
    /// <param name="RowIdUnreadable">True when the row identity could not be parsed as a non-empty GUID.</param>
    /// <value>Beweisdaten einer nicht interpretierbaren Aggregatzeile.</value>
    internal readonly record struct UnreadableAggregateRow(
        AggregateDateKind? DateKind,
        AggregatePeriod? Period,
        DateTime? PeriodStart,
        string? RawValue,
        Guid RowId,
        bool RowIdUnreadable = false);

    /// <summary>
    /// Result of the aggregate read: the parseable bank aggregate rows and the evidence rows
    /// of the unreadable ones.
    /// </summary>
    internal sealed class AggregateReadResult
    {
        /// <summary>Parseable bank aggregate rows of the account.</summary>
        /// <value>Liste der erfolgreich interpretierten Aggregatzeilen.</value>
        public List<AccountIntegrityComparer.AggregateRow> Rows { get; } = new();

        /// <summary>Unreadable rows with their raw text evidence.</summary>
        /// <value>Liste der unlesbaren Aggregatzeilen einschließlich Rohwerten.</value>
        public List<UnreadableAggregateRow> UnreadableRows { get; } = new();
    }

    /// <summary>
    /// Reads all bank posting aggregate rows of one account as raw values.
    /// </summary>
    /// <param name="conn">Open connection.</param>
    /// <param name="tx">Enclosing transaction, if any.</param>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The parseable rows and the unreadable evidence rows.</returns>
    internal static async Task<AggregateReadResult> ReadAggregatesAsync(DbConnection conn, DbTransaction? tx, Guid accountId, CancellationToken ct)
    {
        var result = new AggregateReadResult();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT Id, DateKind, Period, PeriodStart, Amount FROM PostingAggregates WHERE Kind = {BankPostingKindValue} AND AccountId = $id";
        AddParam(cmd, "$id", GuidText(accountId));
        using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var idRaw = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
            var dateKindRaw = reader.IsDBNull(1) ? null : Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture);
            var periodRaw = reader.IsDBNull(2) ? null : Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture);
            var periodStartRaw = reader.IsDBNull(3) ? null : Convert.ToString(reader.GetValue(3), CultureInfo.InvariantCulture);
            var amountRaw = reader.IsDBNull(4) ? null : Convert.ToString(reader.GetValue(4), CultureInfo.InvariantCulture);
            // an unreadable or empty identity is damage of its own kind (E5): the row must never
            // reach an id-based correction, where Guid.Empty would silently match nothing
            var idOk = Guid.TryParse(idRaw, out var rowId) && rowId != Guid.Empty;
            if (!idOk)
            {
                rowId = Guid.Empty;
            }

            var dateKindOk = int.TryParse(dateKindRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dateKindInt);
            var periodOk = int.TryParse(periodRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var periodInt);
            var startOk = TryParseDateTimeRaw(periodStartRaw, out var periodStart);
            var amountOk = decimal.TryParse(amountRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount);

            if (!idOk || !dateKindOk || !periodOk || !startOk || !amountOk)
            {
                var rawEvidence = !amountOk ? amountRaw : (!startOk ? periodStartRaw : (!periodOk ? periodRaw : (!dateKindOk ? dateKindRaw : idRaw)));
                result.UnreadableRows.Add(new UnreadableAggregateRow(
                    dateKindOk ? (AggregateDateKind?)dateKindInt : null,
                    periodOk ? (AggregatePeriod?)periodInt : null,
                    startOk ? periodStart : null,
                    rawEvidence,
                    rowId,
                    RowIdUnreadable: !idOk));
                continue;
            }
            result.Rows.Add(new AccountIntegrityComparer.AggregateRow(
                (AggregateDateKind)dateKindInt, (AggregatePeriod)periodInt, periodStart, amount, rowId));
        }
        return result;
    }
}
