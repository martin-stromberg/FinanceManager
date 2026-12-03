using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace FinanceManager.Infrastructure.Statements.Parsers
{
    /// <summary>
    /// Statement file parser for Sparkasse transaction CSV exports (<see cref="Sparkasse_Csv_StatementFile"/>).
    /// </summary>
    /// <remarks>
    /// All three known header variants ("CSV", "camt.052 als CSV", "MT940 als CSV") are handled through
    /// header-name-based column resolution instead of fixed positions, so renamed or reordered columns and
    /// the differing extra columns (<c>Kategorie</c>, <c>Glaeubiger ID</c>, <c>Kontonummer</c>/<c>BLZ</c>)
    /// do not affect the mapping. Only rows whose <c>Info</c> column reads
    /// <see cref="SparkasseCsvFormat.InfoBookedText"/> produce movements; rows are grouped by
    /// <c>Auftragskonto</c> so a collective export yields one <see cref="StatementParseResult"/> per account.
    /// </remarks>
    public class Sparkasse_CSV_StatementFileParser : BaseStatementFileParser
    {
        private static readonly CultureInfo GermanCulture = CultureInfo.GetCultureInfo("de-DE");

        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_CSV_StatementFileParser"/> class.
        /// </summary>
        /// <param name="logger">Logger instance for logging parser operations and errors.</param>
        public Sparkasse_CSV_StatementFileParser(ILogger<Sparkasse_CSV_StatementFileParser> logger) : base(logger)
        {
        }

        /// <summary>
        /// Parses the specified statement file and returns one <see cref="StatementParseResult"/> per
        /// <c>Auftragskonto</c> found in the file.
        /// </summary>
        /// <param name="statementFile">The statement file to parse. Cannot be null.</param>
        /// <returns>
        /// The parse results in order of first appearance of each account, or <see langword="null"/> when the
        /// file is of a foreign type, misses the required header core, contains a malformed data row or a
        /// non-parseable required field, or yields no booked movements. The failure semantics are
        /// all-or-nothing: a single damaged row rejects the whole file instead of producing a partial result.
        /// </returns>
        public override IReadOnlyList<StatementParseResult>? Parse(IStatementFile statementFile)
        {
            if (statementFile is not Sparkasse_Csv_StatementFile)
            {
                return null;
            }

            try
            {
                return ParseInternal(statementFile);
            }
            catch (Exception ex)
            {
                LogError(ex, "Sparkasse CSV statement file could not be parsed.");
                return null;
            }
        }

        /// <summary>
        /// Parses detailed information from the statement file. Delegates to <see cref="Parse"/>.
        /// </summary>
        /// <param name="statementFile">The statement file to parse. Cannot be null.</param>
        /// <returns>The result.</returns>
        public override IReadOnlyList<StatementParseResult>? ParseDetails(IStatementFile statementFile)
            => Parse(statementFile);

        private IReadOnlyList<StatementParseResult>? ParseInternal(IStatementFile statementFile)
        {
            var lines = statementFile.ReadContent().ToList();
            var headerIndex = lines.FindIndex(line => !SparkasseCsvFormat.IsBlankLine(line));
            if (headerIndex < 0)
            {
                return null;
            }

            var headerLine = lines[headerIndex];
            if (!SparkasseCsvFormat.TryGetHeaderIndexMap(headerLine, out var headerIndexByName)
                || !SparkasseCsvFormat.TrySplitQuotedCsvLine(headerLine, out var headerFields))
            {
                return null;
            }

            var accountOrder = new List<string>();
            var movementsByAccount = new Dictionary<string, List<StatementMovement>>(StringComparer.OrdinalIgnoreCase);

            for (var lineIndex = headerIndex + 1; lineIndex < lines.Count; lineIndex++)
            {
                var line = lines[lineIndex];
                if (SparkasseCsvFormat.IsBlankLine(line))
                {
                    continue;
                }

                if (!SparkasseCsvFormat.TrySplitQuotedCsvLine(line, out var fields) || fields.Count != headerFields.Count)
                {
                    LogWarning($"Data row {lineIndex + 1} of the Sparkasse CSV is malformed (quoted CSV expected, field count must match the header); rejecting the file.");
                    return null;
                }

                if (!TryParseMovement(fields, headerIndexByName, lineIndex, out var account, out var movement))
                {
                    return null;
                }

                if (movement is null)
                {
                    continue;
                }

                if (!movementsByAccount.TryGetValue(account!, out var movements))
                {
                    movements = new List<StatementMovement>();
                    movementsByAccount.Add(account!, movements);
                    accountOrder.Add(account!);
                }

                movements.Add(movement);
            }

            return BuildResults(accountOrder, movementsByAccount);
        }

        /// <summary>
        /// Maps a single data row of a Sparkasse CSV onto a <see cref="StatementMovement"/>.
        /// </summary>
        /// <param name="fields">The field values of the row, already split and count-validated by the caller.</param>
        /// <param name="headerIndexByName">Column index lookup by header name.</param>
        /// <param name="lineIndex">Zero-based index of the row in the file (used for log messages).</param>
        /// <param name="account">
        /// When the method returns <see langword="true"/> and produced a movement, the trimmed
        /// <c>Auftragskonto</c> value the movement belongs to. For skipped rows the value is
        /// <see langword="null"/> or empty (when <c>Auftragskonto</c> itself is empty) and must not
        /// be used; it is only meaningful together with a non-null <paramref name="movement"/>.
        /// </param>
        /// <param name="movement">
        /// When the method returns <see langword="true"/>, the parsed movement, or <see langword="null"/>
        /// when the row is intentionally skipped (non-booked <c>Info</c> status, empty <c>Auftragskonto</c>).
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the row is handled (parsed or skipped); <see langword="false"/>
        /// when a required field cannot be parsed and the whole file must be rejected.
        /// </returns>
        private bool TryParseMovement(
            IReadOnlyList<string> fields,
            IReadOnlyDictionary<string, int> headerIndexByName,
            int lineIndex,
            out string? account,
            out StatementMovement? movement)
        {
            account = null;
            movement = null;

            // The status filter runs before any field *value* is evaluated - but after the structural
            // check of the caller (quoted CSV, matching field count): it protects against deviating
            // field values in rows that are not booked (e.g. "Vorgemerkt"), which must never fail the
            // import; it does not protect against structurally malformed rows.
            if (!string.Equals(GetField(fields, headerIndexByName, "Info").Trim(), SparkasseCsvFormat.InfoBookedText, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            account = GetField(fields, headerIndexByName, "Auftragskonto").Trim();
            if (account.Length == 0)
            {
                LogWarning($"Data row {lineIndex + 1} of the Sparkasse CSV has an empty 'Auftragskonto'; skipping the row.");
                return true;
            }

            // "Buchungstag"/"Valutadatum" use the strict TT.MM.JJ layout; the two-digit year is expanded
            // by the fixed pivot rule documented on SparkasseCsvFormat.ParseTwoDigitYearDate
            // (00-49 -> 20xx, 50-99 -> 19xx).
            if (!SparkasseCsvFormat.ParseTwoDigitYearDate(GetField(fields, headerIndexByName, "Buchungstag"), out var bookingDate))
            {
                LogWarning($"Data row {lineIndex + 1} of the Sparkasse CSV has an unparseable 'Buchungstag'; rejecting the file.");
                return false;
            }

            var valutaRaw = GetField(fields, headerIndexByName, "Valutadatum");
            DateTime valutaDate;
            if (string.IsNullOrWhiteSpace(valutaRaw))
            {
                valutaDate = bookingDate;
            }
            else if (!SparkasseCsvFormat.ParseTwoDigitYearDate(valutaRaw, out valutaDate))
            {
                LogWarning($"Data row {lineIndex + 1} of the Sparkasse CSV has an unparseable 'Valutadatum'; rejecting the file.");
                return false;
            }

            if (!decimal.TryParse(GetField(fields, headerIndexByName, "Betrag"), NumberStyles.Number, GermanCulture, out var amount))
            {
                LogWarning($"Data row {lineIndex + 1} of the Sparkasse CSV has an unparseable 'Betrag'; rejecting the file.");
                return false;
            }

            // "Verwendungszweck" is carried over unchanged - including the MREF+/CRED+ token the MT940
            // CSV variant writes there - so re-imports of the same file produce identical Subject values
            // and the duplicate detection (BookingDate + Subject + Amount) stays deterministic.
            var counterparty = GetField(fields, headerIndexByName, "Beguenstigter/Zahlungspflichtiger").Trim();
            var currencyCode = GetField(fields, headerIndexByName, "Waehrung").Trim();
            var postingDescription = GetField(fields, headerIndexByName, "Buchungstext").Trim();

            movement = new StatementMovement
            {
                BookingDate = bookingDate,
                ValutaDate = valutaDate,
                Amount = amount,
                CurrencyCode = currencyCode.Length == 0 ? null : currencyCode,
                Subject = GetField(fields, headerIndexByName, "Verwendungszweck"),
                Counterparty = counterparty.Length == 0 ? null : counterparty,
                PostingDescription = postingDescription.Length == 0 ? null : postingDescription,
                IsPreview = false,
                IsError = false
            };
            return true;
        }

        /// <summary>
        /// Builds one <see cref="StatementParseResult"/> per account in first-appearance order and assigns
        /// continuous one-based <see cref="StatementMovement.EntryNumber"/> values within each account.
        /// </summary>
        /// <param name="accountOrder">The <c>Auftragskonto</c> values in order of first appearance.</param>
        /// <param name="movementsByAccount">The collected movements per account.</param>
        /// <returns>
        /// The parse results, or <see langword="null"/> when no booked movements were collected.
        /// </returns>
        private static IReadOnlyList<StatementParseResult>? BuildResults(
            IReadOnlyList<string> accountOrder,
            IReadOnlyDictionary<string, List<StatementMovement>> movementsByAccount)
        {
            if (accountOrder.Count == 0)
            {
                return null;
            }

            var results = new List<StatementParseResult>(accountOrder.Count);
            foreach (var account in accountOrder)
            {
                var movements = movementsByAccount[account];
                for (var entryIndex = 0; entryIndex < movements.Count; entryIndex++)
                {
                    movements[entryIndex].EntryNumber = entryIndex + 1;
                }

                var header = new StatementHeader
                {
                    IBAN = account,
                    AccountNumber = account
                };
                results.Add(new StatementParseResult(header, movements));
            }

            return results;
        }

        private static string GetField(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> headerIndexByName, string name)
            => fields[headerIndexByName[name]];
    }
}
