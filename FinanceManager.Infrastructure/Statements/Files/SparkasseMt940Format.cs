using System.Globalization;
using System.Text;

namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Single source of the format signature and parsing helpers for Sparkasse MT940 (SWIFT) text exports.
    /// The exports are plain text files organized in blocks: a block starts with a <c>:20:</c> tag line and
    /// ends with a <c>-</c> line; every tag occupies one logical line that may be wrapped across several
    /// physical lines (continuation lines carry no delimiter of their own). The recognition is generic - it
    /// is driven solely by the SWIFT tag structure (<c>:20:</c>/<c>:25:</c>/<c>:60F:</c> or <c>:60M:</c>) and
    /// is not bound to a specific Sparkasse institution, BIC or bank code.
    /// </summary>
    internal static class SparkasseMt940Format
    {
        /// <summary>
        /// Fixed pivot for the <c>YYMMDD</c> dates used by SWIFT tags: two-digit years 00-49 map to
        /// 2000-2049, years 50-99 map to 1950-1999. This mirrors the
        /// <see cref="SparkasseCsvFormat.ParseTwoDigitYearDate"/> rule so all Sparkasse formats share one
        /// documented year-expansion semantics. Known limit: bookings dated 2050 or later would be mapped
        /// into the 20th century.
        /// </summary>
        private const int TwoDigitYearPivot = 49;

        /// <summary>
        /// Determines whether a decoded line starts a SWIFT tag: <c>:</c> followed by two ASCII digits, an
        /// optional ASCII tag letter (<c>:60F:</c>, <c>:28C:</c>) and a closing <c>:</c>.
        /// </summary>
        /// <param name="line">The decoded line to check.</param>
        /// <returns><see langword="true"/> when the line matches the tag pattern <c>^:[0-9]{2}[A-Za-z]?:</c>.</returns>
        /// <remarks>
        /// A byte order mark that decoding leaves as <c>U+FEFF</c> at the start of the file's first line is
        /// ignored so BOM-prefixed files are recognized like their BOM-less equivalents.
        /// </remarks>
        public static bool IsTagLine(string? line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return false;
            }

            var pos = line[0] == '\uFEFF' ? 1 : 0;
            if (line.Length - pos < 4 || line[pos] != ':' || !char.IsAsciiDigit(line[pos + 1]) || !char.IsAsciiDigit(line[pos + 2]))
            {
                return false;
            }

            if (line[pos + 3] == ':')
            {
                return true;
            }

            return line.Length - pos >= 5 && char.IsAsciiLetter(line[pos + 3]) && line[pos + 4] == ':';
        }

        /// <summary>
        /// Splits a tag line into its tag name (e.g. <c>20</c>, <c>60F</c>, <c>86</c>) and the raw tag
        /// content following the closing colon.
        /// </summary>
        /// <param name="line">The line to split. Must satisfy <see cref="IsTagLine"/>.</param>
        /// <param name="tagName">When the method returns <see langword="true"/>, the tag name between the colons.</param>
        /// <param name="content">When the method returns <see langword="true"/>, the raw tag content.</param>
        /// <returns><see langword="true"/> when the line is a tag line; otherwise <see langword="false"/>.</returns>
        public static bool TryParseTag(string? line, out string tagName, out string content)
        {
            tagName = string.Empty;
            content = string.Empty;
            if (!IsTagLine(line))
            {
                return false;
            }

            var pos = line![0] == '\uFEFF' ? 1 : 0;
            var closingColon = line.IndexOf(':', pos + 1);
            tagName = line.Substring(pos + 1, closingColon - pos - 1);
            content = line.Substring(closingColon + 1);
            return true;
        }

        /// <summary>
        /// Determines whether a decoded line is a SWIFT block terminator: a lone <c>-</c> (surrounding
        /// whitespace tolerated, e.g. the closing line of a file written without a trailing newline).
        /// </summary>
        /// <param name="line">The decoded line to check.</param>
        /// <returns><see langword="true"/> when the trimmed line consists of exactly <c>-</c>.</returns>
        public static bool IsBlockEnd(string? line)
            => line is not null && line.Trim() == "-";

        /// <summary>
        /// Verifies the MT940 recognition signature on the decoded lines: the first non-blank line must be
        /// a <c>:20:</c> tag, and the first block (everything up to the first <c>-</c> terminator or the end
        /// of the file) must contain a <c>:25:</c> tag and a <c>:60F:</c> or <c>:60M:</c> tag.
        /// </summary>
        /// <param name="lines">The decoded lines of the file.</param>
        /// <returns><see langword="true"/> when the signature is present; otherwise <see langword="false"/>.</returns>
        /// <remarks>
        /// The <c>:20:</c>/<c>:25:</c>/<c>:60</c> trio is strict enough that plain text files, the quoted
        /// Sparkasse CSVs, ING CSVs, backup JSON and similar content are never claimed; binary files are
        /// already rejected upstream by the encoding detection.
        /// </remarks>
        public static bool HasMt940Signature(IEnumerable<string> lines)
        {
            var seenTag20 = false;
            var seenTag25 = false;
            var seenTag60 = false;
            var firstContentLineSeen = false;
            foreach (var line in lines)
            {
                if (SparkasseCsvFormat.IsBlankLine(line))
                {
                    continue;
                }

                if (!firstContentLineSeen)
                {
                    firstContentLineSeen = true;
                    if (!TryParseTag(line, out var firstTagName, out _) || firstTagName != "20")
                    {
                        return false;
                    }

                    seenTag20 = true;
                    continue;
                }

                if (IsBlockEnd(line))
                {
                    break;
                }

                if (TryParseTag(line, out var tagName, out _))
                {
                    if (tagName == "25")
                    {
                        seenTag25 = true;
                    }
                    else if (tagName is "60F" or "60M")
                    {
                        seenTag60 = true;
                    }
                }
            }

            return seenTag20 && seenTag25 && seenTag60;
        }

        /// <summary>
        /// Parses a SWIFT <c>YYMMDD</c> date and expands the two-digit year using the fixed pivot rule
        /// documented at <see cref="TwoDigitYearPivot"/>.
        /// </summary>
        /// <param name="value">The raw date value (exactly six digits, e.g. <c>261103</c>).</param>
        /// <param name="result">When the method returns <see langword="true"/>, the parsed date.</param>
        /// <returns><see langword="true"/> when the value is a valid <c>YYMMDD</c> date; otherwise <see langword="false"/>.</returns>
        public static bool ParseSwiftDate(string? value, out DateTime result)
        {
            result = default;
            if (string.IsNullOrEmpty(value) || value.Length != 6 || !value.All(char.IsAsciiDigit))
            {
                return false;
            }

            var yearTwoDigits = (value[0] - '0') * 10 + (value[1] - '0');
            var month = (value[2] - '0') * 10 + (value[3] - '0');
            var day = (value[4] - '0') * 10 + (value[5] - '0');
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

        /// <summary>
        /// Decomposes the content of a <c>:61:</c> statement line into value date, booking date, signed
        /// amount and transaction code, and decides whether the line represents a booked movement.
        /// </summary>
        /// <param name="content">
        /// The logical tag content (physical continuation lines already joined without a separator),
        /// e.g. <c>2611031102CR139,00N071NONREF</c>.
        /// </param>
        /// <param name="statementLine">
        /// When the method returns <see langword="true"/>, the decomposed line. <see cref="Mt940StatementLine.ProducesMovement"/>
        /// is <see langword="false"/> for <c>EC</c>/<c>ED</c> (expected/vorgemerkt) marks and for
        /// transaction codes without the <c>N</c> prefix - such lines are parsed but produce no entry.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the line is structurally well-formed; otherwise
        /// <see langword="false"/> (malformed date, mark, amount or transaction code).
        /// </returns>
        /// <remarks>
        /// Layout: <c>YYMMDD</c> value date, optional <c>MMDD</c> entry date, debit/credit mark
        /// (<c>C</c>/<c>D</c>, reversal <c>RC</c>/<c>RD</c>, expected <c>EC</c>/<c>ED</c>) with an optional
        /// single-letter funds code (e.g. the <c>R</c> in <c>CR</c>), decimal-comma amount, four-character
        /// transaction code (<c>N</c> + 3 alphanumeric characters) and a customer/bank reference part that
        /// is read but not mapped. The booking year of an <c>MMDD</c>-only entry date defaults to the value
        /// date's year; when the booking month/day exceeds the value date's month/day the previous year is
        /// assumed (booking in December, value date in January). Reversal marks follow the standard MT940
        /// semantics: <c>RC</c> reverses a credit into a debit (negative) and <c>RD</c> a debit into a
        /// credit (positive).
        /// </remarks>
        public static bool TryParseStatementLine61(string content, out Mt940StatementLine? statementLine)
        {
            statementLine = null;
            if (string.IsNullOrEmpty(content) || content.Length < 7 || !ParseSwiftDate(content.Substring(0, 6), out var valutaDate))
            {
                return false;
            }

            var pos = 6;
            var bookingDate = valutaDate;
            var digitCount = 0;
            while (pos + digitCount < content.Length && char.IsAsciiDigit(content[pos + digitCount]))
            {
                digitCount++;
            }

            if (digitCount > 0)
            {
                // Fewer than four digits before the mark cannot be a complete MMDD entry date.
                if (digitCount < 4)
                {
                    return false;
                }

                var bookingMonth = (content[pos] - '0') * 10 + (content[pos + 1] - '0');
                var bookingDay = (content[pos + 2] - '0') * 10 + (content[pos + 3] - '0');
                var bookingYear = valutaDate.Year;
                if (bookingMonth > valutaDate.Month
                    || (bookingMonth == valutaDate.Month && bookingDay > valutaDate.Day))
                {
                    bookingYear--;
                }

                try
                {
                    bookingDate = new DateTime(bookingYear, bookingMonth, bookingDay);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return false;
                }

                pos += 4;
            }

            if (pos >= content.Length)
            {
                return false;
            }

            int sign;
            var isExpectedMark = false;
            var mark = content[pos];
            if (mark is 'R' or 'E')
            {
                if (pos + 1 >= content.Length || content[pos + 1] is not ('C' or 'D'))
                {
                    return false;
                }

                var credit = content[pos + 1] == 'C';
                sign = mark == 'R' ? (credit ? -1 : 1) : (credit ? 1 : -1);
                isExpectedMark = mark == 'E';
                pos += 2;
            }
            else if (mark is 'C' or 'D')
            {
                sign = mark == 'C' ? 1 : -1;
                pos += 1;
            }
            else
            {
                return false;
            }

            // A letter between the mark and the amount digits is the optional funds code (e.g. "CR").
            if (pos < content.Length && char.IsAsciiLetter(content[pos]))
            {
                pos += 1;
            }

            var intStart = pos;
            while (pos < content.Length && char.IsAsciiDigit(content[pos]))
            {
                pos++;
            }

            var intDigits = content.Substring(intStart, pos - intStart);
            if (intDigits.Length == 0 || pos >= content.Length || content[pos] != ',')
            {
                return false;
            }

            pos++;
            var fracStart = pos;
            while (pos < content.Length && char.IsAsciiDigit(content[pos]))
            {
                pos++;
            }

            var fracDigits = content.Substring(fracStart, pos - fracStart);
            if (fracDigits.Length == 0
                || !decimal.TryParse($"{intDigits}.{fracDigits}", NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
            {
                return false;
            }

            if (pos + 4 > content.Length || !char.IsAsciiLetter(content[pos]))
            {
                return false;
            }

            var transactionCode = content.Substring(pos, 4);
            var producesMovement = false;
            if (transactionCode[0] == 'N')
            {
                if (!transactionCode.Skip(1).All(char.IsAsciiLetterOrDigit))
                {
                    return false;
                }

                producesMovement = !isExpectedMark;
            }

            statementLine = new Mt940StatementLine
            {
                ValutaDate = valutaDate,
                BookingDate = bookingDate,
                Amount = sign * amount,
                TransactionCode = transactionCode,
                ProducesMovement = producesMovement
            };
            return true;
        }

        /// <summary>
        /// Decomposes the content of a <c>:86:</c> remittance-information tag into its
        /// <c>?NN</c>-subfield segments.
        /// </summary>
        /// <param name="content">
        /// The logical tag content (physical continuation lines already joined without a separator),
        /// e.g. <c>166?00SONST.GUTSCHRIFT?107035?20MREF+…</c>.
        /// </param>
        /// <returns>The structured subfields of the tag.</returns>
        /// <remarks>
        /// An optional three-digit transaction code (Geschäftsvorfallcode, e.g. <c>166</c>) may precede the
        /// first <c>?</c> and is read but not mapped. Segment boundaries are <c>?</c> followed by two
        /// digits. <c>?20</c> through <c>?29</c> are concatenated in order of appearance into
        /// <see cref="Mt940Tag86.Subject"/> without any trimming so the result stays byte-identical to the
        /// CSV <c>Verwendungszweck</c> column (a prerequisite of the cross-format duplicate detection).
        /// <c>?32</c>/<c>?33</c> form the counterparty name, <c>?00</c> (plus an optional <c>?34</c>
        /// appended with a single space) the posting description; <c>?30</c>/<c>?31</c> are read but not
        /// mapped because the draft model has no counterparty account fields. A trailing <c>?</c> or
        /// <c>?N</c> fragment that cannot open a subfield (fewer than two characters follow the
        /// <c>?</c>) is discarded instead of being appended to the last segment value.
        /// </remarks>
        public static Mt940Tag86 ParseTag86(string content)
        {
            var result = new Mt940Tag86();
            if (string.IsNullOrEmpty(content))
            {
                return result;
            }

            var pos = 0;
            if (content.Length >= 3 && char.IsAsciiDigit(content[0]) && char.IsAsciiDigit(content[1]) && char.IsAsciiDigit(content[2]))
            {
                result.TransactionCode = content.Substring(0, 3);
                pos = 3;
            }

            var segments = new List<KeyValuePair<string, string>>();
            var index = pos;
            while (index < content.Length)
            {
                if (IsSubfieldBoundary(content, index))
                {
                    var tag = content.Substring(index + 1, 2);
                    var valueStart = index + 3;
                    var end = valueStart;
                    while (end < content.Length && !IsSubfieldBoundary(content, end))
                    {
                        if (content[end] == '?' && end + 2 >= content.Length)
                        {
                            break;
                        }

                        end++;
                    }

                    segments.Add(new KeyValuePair<string, string>(tag, content.Substring(valueStart, end - valueStart)));
                    index = end;
                }
                else
                {
                    index++;
                }
            }

            var subject = new StringBuilder();
            string? postingDescription = null;
            string? postingDescriptionSuffix = null;
            string? counterpartyBic = null;
            string? counterpartyAccount = null;
            var counterparty = new StringBuilder();
            var hasCounterparty = false;
            foreach (var segment in segments)
            {
                switch (segment.Key)
                {
                    case "00":
                        postingDescription = AppendSubfield(postingDescription, segment.Value);
                        break;
                    case "30":
                        counterpartyBic = AppendSubfield(counterpartyBic, segment.Value);
                        break;
                    case "31":
                        counterpartyAccount = AppendSubfield(counterpartyAccount, segment.Value);
                        break;
                    case "32":
                    case "33":
                        counterparty.Append(segment.Value);
                        hasCounterparty = true;
                        break;
                    case "34":
                        postingDescriptionSuffix = AppendSubfield(postingDescriptionSuffix, segment.Value);
                        break;
                    default:
                        if (int.TryParse(segment.Key, out var subfieldNumber) && subfieldNumber is >= 20 and <= 29)
                        {
                            subject.Append(segment.Value);
                        }

                        break;
                }
            }

            result.Subject = subject.ToString();
            if (postingDescription is not null || postingDescriptionSuffix is not null)
            {
                result.PostingDescription = postingDescriptionSuffix is null
                    ? postingDescription
                    : (postingDescription is null ? postingDescriptionSuffix : postingDescription + " " + postingDescriptionSuffix);
            }

            if (hasCounterparty && counterparty.Length > 0)
            {
                result.Counterparty = counterparty.ToString();
            }

            result.CounterpartyBic = counterpartyBic;
            result.CounterpartyAccount = counterpartyAccount;
            return result;
        }

        /// <summary>
        /// Decomposes the content of a balance tag (<c>:60F:</c>/<c>:60M:</c>/<c>:62F:</c>/<c>:62M:</c>):
        /// <c>C</c>/<c>D</c> mark, <c>YYMMDD</c> date, three-letter currency and the balance amount.
        /// </summary>
        /// <param name="content">The tag content, e.g. <c>C260803EUR30653,36</c>.</param>
        /// <param name="date">When the method returns <see langword="true"/>, the balance date.</param>
        /// <param name="currencyCode">When the method returns <see langword="true"/>, the three-letter currency code.</param>
        /// <returns>
        /// <see langword="true"/> when mark, date and currency could be extracted; otherwise
        /// <see langword="false"/>. The amount itself is not validated - balance lines are read tolerantly
        /// because they only feed currency and period information.
        /// </returns>
        public static bool TryParseBalanceTag(string? content, out DateTime date, out string? currencyCode)
        {
            date = default;
            currencyCode = null;
            if (string.IsNullOrEmpty(content) || content.Length < 10 || content[0] is not ('C' or 'D'))
            {
                return false;
            }

            if (!ParseSwiftDate(content.Substring(1, 6), out date))
            {
                return false;
            }

            currencyCode = content.Substring(7, 3);
            return true;
        }

        /// <summary>
        /// Derives a German IBAN from a <c>:25:</c> account identification: either the value already is an
        /// IBAN (whitespace tolerated) or it has the <c>BLZ/Kontonummer</c> shape, in which case the check
        /// digits are computed via the mod-97 procedure over <c>BBAN + "131400"</c> (country code
        /// <c>DE</c> + placeholder <c>00</c>).
        /// </summary>
        /// <param name="accountIdentification">The raw <c>:25:</c> content, e.g. <c>40050150/0454091869</c>.</param>
        /// <param name="iban">When the method returns <see langword="true"/>, the derived or adopted IBAN.</param>
        /// <returns>
        /// <see langword="true"/> when an IBAN could be derived or adopted; otherwise
        /// <see langword="false"/> (account number longer than 10 digits, non-numeric parts, bank code
        /// other than 8 digits, or a value that matches neither shape).
        /// </returns>
        /// <remarks>
        /// The account number is left-padded with zeros to 10 digits. Verified example:
        /// <c>40050150/0454091869</c> → <c>DE60400501500454091869</c>. When the derivation fails the caller
        /// leaves the header IBAN empty rather than emitting a wrong value - the account-name fallback and
        /// the assignment dialog then take over.
        /// </remarks>
        public static bool TryDeriveGermanIban(string? accountIdentification, out string? iban)
        {
            iban = null;
            if (string.IsNullOrWhiteSpace(accountIdentification))
            {
                return false;
            }

            var trimmed = accountIdentification.Trim();
            var slashIndex = trimmed.IndexOf('/');
            if (slashIndex >= 0)
            {
                var bankCode = trimmed.Substring(0, slashIndex);
                var accountNumber = trimmed.Substring(slashIndex + 1);
                if (bankCode.Length != 8 || !bankCode.All(char.IsAsciiDigit)
                    || accountNumber.Length is < 1 or > 10 || !accountNumber.All(char.IsAsciiDigit))
                {
                    return false;
                }

                var bban = bankCode + accountNumber.PadLeft(10, '0');
                var checkDigits = ComputeGermanIbanCheckDigits(bban);
                iban = $"DE{checkDigits}{bban}";
                return true;
            }

            var compact = new string(trimmed.Where(character => !char.IsWhiteSpace(character)).ToArray());
            if (compact.Length is >= 15 and <= 34
                && char.IsAsciiLetterUpper(compact[0]) && char.IsAsciiLetterUpper(compact[1])
                && char.IsAsciiDigit(compact[2]) && char.IsAsciiDigit(compact[3])
                && compact.Skip(4).All(character => char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character)))
            {
                iban = compact;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Computes the two check digits of a German IBAN for the given 18-digit BBAN
        /// (bank code + 10-digit account number) via <c>98 - (BBAN + "131400") mod 97</c>.
        /// </summary>
        /// <param name="bban">The 18-digit BBAN.</param>
        /// <returns>The two check digits as a zero-padded string.</returns>
        private static string ComputeGermanIbanCheckDigits(string bban)
        {
            var remainder = 0;
            foreach (var character in bban + "131400")
            {
                remainder = (remainder * 10 + (character - '0')) % 97;
            }

            return (98 - remainder).ToString("D2", CultureInfo.InvariantCulture);
        }

        private static bool IsSubfieldBoundary(string content, int index)
            => content[index] == '?'
               && index + 2 < content.Length
               && char.IsAsciiDigit(content[index + 1])
               && char.IsAsciiDigit(content[index + 2]);

        private static string AppendSubfield(string? current, string value)
            => current is null ? value : current + value;
    }

    /// <summary>
    /// The decomposed content of a <c>:61:</c> statement line.
    /// </summary>
    internal sealed class Mt940StatementLine
    {
        /// <summary>Gets the value date (<c>YYMMDD</c>) of the movement.</summary>
        public required DateTime ValutaDate { get; init; }

        /// <summary>Gets the booking date (optional <c>MMDD</c> entry date with the value date's year rule,
        /// falling back to <see cref="ValutaDate"/> when absent).</summary>
        public required DateTime BookingDate { get; init; }

        /// <summary>Gets the signed amount (<c>C</c>/<c>RD</c> positive, <c>D</c>/<c>RC</c> negative).</summary>
        public required decimal Amount { get; init; }

        /// <summary>Gets the four-character transaction code (e.g. <c>N071</c>).</summary>
        public required string TransactionCode { get; init; }

        /// <summary>
        /// Gets a value indicating whether the line represents a booked movement (<c>N</c>-prefixed
        /// transaction code and no <c>EC</c>/<c>ED</c> mark) and therefore produces a draft entry.
        /// </summary>
        public required bool ProducesMovement { get; init; }
    }

    /// <summary>
    /// The structured content of a <c>:86:</c> remittance-information tag.
    /// </summary>
    internal sealed class Mt940Tag86
    {
        /// <summary>Gets the optional three-digit transaction code (Geschäftsvorfallcode) preceding the
        /// subfields, e.g. <c>166</c>. Read but not mapped.</summary>
        public string? TransactionCode { get; internal set; }

        /// <summary>Gets the booking text composed of <c>?00</c> plus an optional <c>?34</c> suffix
        /// separated by a single space; <see langword="null"/> when neither subfield is present.</summary>
        public string? PostingDescription { get; internal set; }

        /// <summary>Gets the purpose text: <c>?20</c> through <c>?29</c> concatenated in order of
        /// appearance without trimming; <see cref="string.Empty"/> when no such subfield is present.</summary>
        public string Subject { get; internal set; } = string.Empty;

        /// <summary>Gets the counterparty name composed of <c>?32</c>/<c>?33</c>;
        /// <see langword="null"/> when no such subfield carries content.</summary>
        public string? Counterparty { get; internal set; }

        /// <summary>Gets the counterparty BIC (<c>?30</c>). Read but not mapped onto the draft model.</summary>
        public string? CounterpartyBic { get; internal set; }

        /// <summary>Gets the counterparty account or IBAN (<c>?31</c>). Read but not mapped onto the draft model.</summary>
        public string? CounterpartyAccount { get; internal set; }
    }
}
