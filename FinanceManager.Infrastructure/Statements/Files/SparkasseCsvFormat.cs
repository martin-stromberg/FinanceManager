namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Single source of the format signature and parsing helpers for Sparkasse transaction CSV exports.
    /// The exports are <c>;</c>-separated files in which every field (including the header names) is wrapped in
    /// double quotes; <c>""</c> inside a field encodes a literal quote character. Three header variants are
    /// known (full export incl. <c>Kategorie</c>, the camt.052 CSV export without <c>Kategorie</c>, and the
    /// MT940 CSV export with <c>Kontonummer</c>/<c>BLZ</c> columns) - all share the required core named in
    /// <see cref="RequiredHeaderNames"/>, so columns are always resolved by header name, never by position.
    /// </summary>
    internal static class SparkasseCsvFormat
    {
        /// <summary>
        /// Header names every supported Sparkasse CSV variant must contain (compared with
        /// <see cref="StringComparison.OrdinalIgnoreCase"/>, order-independent).
        /// </summary>
        public static readonly IReadOnlyList<string> RequiredHeaderNames = new[]
        {
            "Auftragskonto",
            "Buchungstag",
            "Valutadatum",
            "Buchungstext",
            "Verwendungszweck",
            "Beguenstigter/Zahlungspflichtiger",
            "Betrag",
            "Waehrung",
            "Info"
        };

        /// <summary>
        /// Value of the <c>Info</c> column that marks a row as a booked transaction; rows with any other
        /// status (e.g. <c>Vorgemerkt</c>) are skipped before their fields are evaluated.
        /// </summary>
        public const string InfoBookedText = "Umsatz gebucht";

        /// <summary>
        /// Determines whether a decoded line carries no payload: it is <see langword="null"/>, empty,
        /// whitespace-only or consists solely of a byte order mark that the decoding left as
        /// <c>U+FEFF</c> at the start of the file's first line.
        /// </summary>
        /// <param name="line">The decoded line to check.</param>
        /// <returns><see langword="true"/> when the line contains no content worth parsing.</returns>
        public static bool IsBlankLine(string? line)
            => string.IsNullOrWhiteSpace(line?.TrimStart('\uFEFF'));

        /// <summary>
        /// Fixed pivot for the <c>TT.MM.JJ</c> dates used by the export: two-digit years 00-49 map to
        /// 2000-2049, years 50-99 map to 1950-1999. This mirrors the <see cref="System.Globalization.Calendar.TwoDigitYearMax"/>
        /// semantics (.NET default 2049) the template-based parsers use implicitly via <c>DateTime.Parse</c>
        /// with the <c>de-DE</c> culture, but is implemented as a constant so the rule stays deterministic
        /// and documented instead of depending on a mutable culture setting. Known limit: bookings dated
        /// 2050 or later would be mapped into the 20th century.
        /// </summary>
        private const int TwoDigitYearPivot = 49;

        /// <summary>
        /// Splits a fully quoted <c>;</c>-separated CSV line (<c>"a";"b";...</c>) into its field values.
        /// Every field must be enclosed in double quotes; a doubled quote (<c>""</c>) inside a field is
        /// unescaped to a single quote character.
        /// </summary>
        /// <param name="line">The line to split. Must not be null or empty.</param>
        /// <param name="fields">When the method returns <see langword="true"/>, the field values in order of appearance.</param>
        /// <returns>
        /// <see langword="true"/> when the line is a well-formed fully quoted CSV line; otherwise
        /// <see langword="false"/> (unquoted or malformed content, e.g. a missing closing quote, a trailing
        /// separator, or characters between a closing quote and the separator).
        /// </returns>
        /// <remarks>
        /// Fields are split per physical line: a quoted field containing an embedded line break cannot be
        /// represented, because <see cref="TextStatementFile.ReadContent"/> already splits the file into
        /// lines. Such a file fails the field-count validation in the parser and is rejected as a whole.
        /// A byte order mark that decoding leaves as <c>U+FEFF</c> at the start of the file's first line
        /// is ignored, so BOM-prefixed files pass the quoted-line check like their BOM-less equivalents.
        /// </remarks>
        public static bool TrySplitQuotedCsvLine(string line, out IReadOnlyList<string> fields)
        {
            fields = Array.Empty<string>();
            if (string.IsNullOrEmpty(line))
            {
                return false;
            }

            var result = new List<string>();
            // Skip a decoded byte order mark (U+FEFF) that can only legitimately sit at the start of
            // the first line; it must not be mistaken for an unquoted character.
            var pos = line[0] == '\uFEFF' ? 1 : 0;
            while (pos < line.Length)
            {
                if (line[pos] != '"')
                {
                    return false;
                }

                pos++;
                var value = new System.Text.StringBuilder();
                var closed = false;
                while (pos < line.Length)
                {
                    var ch = line[pos];
                    if (ch == '"')
                    {
                        if (pos + 1 < line.Length && line[pos + 1] == '"')
                        {
                            value.Append('"');
                            pos += 2;
                            continue;
                        }

                        pos++;
                        closed = true;
                        break;
                    }

                    value.Append(ch);
                    pos++;
                }

                if (!closed)
                {
                    return false;
                }

                result.Add(value.ToString());
                if (pos == line.Length)
                {
                    break;
                }

                if (line[pos] != ';')
                {
                    return false;
                }

                pos++;
                if (pos == line.Length)
                {
                    return false;
                }
            }

            fields = result;
            return result.Count > 0;
        }

        /// <summary>
        /// Builds a header-name-to-column-index map for a quoted header line and verifies that all names from
        /// <see cref="RequiredHeaderNames"/> are present.
        /// </summary>
        /// <param name="headerLine">The header line of the CSV file.</param>
        /// <param name="headerIndexByName">
        /// When the method returns <see langword="true"/>, a map of every header name in the line (including
        /// non-required columns) to its zero-based column index, compared with
        /// <see cref="StringComparer.OrdinalIgnoreCase"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the line is a fully quoted CSV line containing every required header
        /// name (order-independent); otherwise <see langword="false"/>.
        /// </returns>
        public static bool TryGetHeaderIndexMap(string headerLine, out IReadOnlyDictionary<string, int> headerIndexByName)
        {
            headerIndexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (!TrySplitQuotedCsvLine(headerLine, out var headerFields))
            {
                return false;
            }

            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < headerFields.Count; index++)
            {
                var name = headerFields[index].Trim();
                if (name.Length > 0 && !map.ContainsKey(name))
                {
                    map.Add(name, index);
                }
            }

            foreach (var required in RequiredHeaderNames)
            {
                if (!map.ContainsKey(required))
                {
                    return false;
                }
            }

            headerIndexByName = map;
            return true;
        }

        /// <summary>
        /// Parses a date in the strict <c>TT.MM.JJ</c> format used by the export and expands the two-digit
        /// year using the fixed pivot rule documented at <see cref="TwoDigitYearPivot"/>.
        /// </summary>
        /// <param name="value">The raw date value (exactly eight characters, e.g. <c>02.11.26</c>).</param>
        /// <param name="result">When the method returns <see langword="true"/>, the parsed date.</param>
        /// <returns><see langword="true"/> when the value is a valid <c>TT.MM.JJ</c> date; otherwise <see langword="false"/>.</returns>
        public static bool ParseTwoDigitYearDate(string value, out DateTime result)
        {
            result = default;
            if (string.IsNullOrEmpty(value) || value.Length != 8
                || value[2] != '.' || value[5] != '.'
                || !char.IsDigit(value[0]) || !char.IsDigit(value[1])
                || !char.IsDigit(value[3]) || !char.IsDigit(value[4])
                || !char.IsDigit(value[6]) || !char.IsDigit(value[7]))
            {
                return false;
            }

            var day = (value[0] - '0') * 10 + (value[1] - '0');
            var month = (value[3] - '0') * 10 + (value[4] - '0');
            var yearTwoDigits = (value[6] - '0') * 10 + (value[7] - '0');
            var year = yearTwoDigits <= TwoDigitYearPivot ? 2000 + yearTwoDigits : 1900 + yearTwoDigits;
            try
            {
                result = new DateTime(year, month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
    }
}
