using FinanceManager.Infrastructure.Accounts;
using System;
using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Accounts
{
    /// <summary>
    /// Verifies that <see cref="SqliteAccountRawReader.TryParseEfDateTimeFast"/> is a pure cost
    /// optimization: for every canonical EF Core text format it must produce bit-identical results
    /// (ticks and kind) to the general invariant roundtrip parse, and for every non-canonical input
    /// it must decline so the fallback in <see cref="SqliteAccountRawReader.TryParseDateTimeRaw"/>
    /// keeps the corruption-tolerant semantics of the general parse unchanged.
    /// </summary>
    public sealed class SqliteAccountRawReaderDateTimeTests
    {
        private static bool TryParseGeneral(string? raw, out DateTime value)
        {
            return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
        }

        private static IEnumerable<string> CanonicalFormats()
        {
            // boundary times, boundary dates and fraction lengths 0-7
            yield return "0001-01-01 00:00:00";
            yield return "9999-12-31 23:59:59";
            yield return "9999-12-31 23:59:59.9999999";
            yield return "0001-01-01 00:00:00.0000001";
            yield return "2025-01-15 10:30:45";
            yield return "2025-02-28 23:59:59.9999999";
            yield return "2024-02-29 12:00:00.5";
            yield return "2000-02-29 00:00:00.1234567";
            yield return "1900-01-01 06:30:15.0000000";
            yield return "2025-12-31 00:00:00.1";
            yield return "2025-12-31 00:00:00.12";
            yield return "2025-12-31 00:00:00.123";
            yield return "2025-12-31 00:00:00.1234";
            yield return "2025-12-31 00:00:00.12345";
            yield return "2025-12-31 00:00:00.123456";
            yield return "2025-12-31 00:00:00.1234567";
            yield return "2025-12-31 00:00:00.0000010";
            yield return "2025-12-31 00:00:00.9000000";
            yield return "0100-06-15 08:15:42.7654321";
            yield return "4711-11-24 17:58:03.0010000";
        }

        /// <summary>
        /// Verifies that every canonical EF text format is accepted by the fast path and yields
        /// exactly the same ticks and the same kind as the general invariant roundtrip parse.
        /// </summary>
        [Fact]
        public void TryParseEfDateTimeFast_ShouldMatchGeneralParse_WhenFormatIsCanonical()
        {
            foreach (var text in CanonicalFormats())
            {
                var fastOk = SqliteAccountRawReader.TryParseEfDateTimeFast(text, out var fastValue);
                var generalOk = TryParseGeneral(text, out var generalValue);
                Assert.True(generalOk, $"general parse should accept canonical input '{text}'");
                Assert.True(fastOk, $"fast path should accept canonical input '{text}'");
                Assert.Equal(generalValue.Ticks, fastValue.Ticks);
                Assert.Equal(generalValue.Kind, fastValue.Kind);
                Assert.Equal(DateTimeKind.Unspecified, fastValue.Kind);
            }
        }

        private static IEnumerable<string> NonCanonicalFormats()
        {
            yield return null!;
            yield return string.Empty;
            yield return " ";
            yield return "garbage";
            yield return "2025-01-15"; // date only, shorter than 19 chars
            yield return "2025-1-15 10:30:45"; // single-digit month
            yield return "2025-01-15T10:30:45"; // T separator instead of space
            yield return "2025/01/15 10:30:45"; // wrong date separator
            yield return "2025-01-15 10:30:45Z"; // trailing zone marker
            yield return "2025-01-15 10:30:45.12345678"; // eight fraction digits
            yield return "2025-01-15 10:30:45."; // dot without digits
            yield return "2025-01-15 10:30:45,123"; // comma fraction separator
            yield return "2025-01-15 10-30-45"; // wrong time separator
            yield return "2025-01-15  10:30:45"; // double space
            yield return " 2025-01-15 10:30:45"; // leading whitespace
            yield return "2025-01-15 10:30:45 "; // trailing whitespace
            yield return "2025-13-15 10:30:45"; // month out of range
            yield return "2025-00-15 10:30:45"; // month zero
            yield return "2025-01-32 10:30:45"; // day out of range
            yield return "2025-01-00 10:30:45"; // day zero
            yield return "2025-01-15 24:30:45"; // hour out of range
            yield return "2025-01-15 10:60:45"; // minute out of range
            yield return "2025-01-15 10:30:60"; // second out of range
            yield return "2025-02-30 10:30:45"; // invalid calendar date in valid ranges
            yield return "0000-01-15 10:30:45"; // year zero
            yield return "abcd-01-15 10:30:45"; // non-digit year
            yield return "2025-01-15 10:30:4a"; // non-digit second
            yield return "2025-01-15 10:30:45.12a4567"; // non-digit fraction
        }

        /// <summary>
        /// Verifies that non-canonical inputs are never parsed by the fast path itself: it returns
        /// false and leaves the decision to the general fallback, so corrupt or unusual values keep
        /// the exact semantics of the pure general parse.
        /// </summary>
        [Fact]
        public void TryParseEfDateTimeFast_ShouldDecline_WhenFormatIsNotCanonical()
        {
            foreach (var text in NonCanonicalFormats())
            {
                var fastOk = SqliteAccountRawReader.TryParseEfDateTimeFast(text, out _);
                Assert.False(fastOk, $"fast path must not parse non-canonical input '{text}'");
            }
        }

        /// <summary>
        /// Verifies that the combined raw parse (fast path plus fallback) is semantically identical
        /// to the pure general parse for every non-canonical input: same success flag, same ticks,
        /// same kind — the corruption tolerance never changes.
        /// </summary>
        [Fact]
        public void TryParseDateTimeRaw_ShouldMatchGeneralParse_WhenFormatIsNotCanonical()
        {
            foreach (var text in NonCanonicalFormats())
            {
                var rawOk = SqliteAccountRawReader.TryParseDateTimeRaw(text, out var rawValue);
                var generalOk = TryParseGeneral(text, out var generalValue);
                Assert.Equal(generalOk, rawOk);
                if (generalOk)
                {
                    Assert.Equal(generalValue.Ticks, rawValue.Ticks);
                    Assert.Equal(generalValue.Kind, rawValue.Kind);
                }
            }
        }

        /// <summary>
        /// Verifies bit equality of fast path and general parse over a wide deterministic sweep of
        /// year/month/day/time combinations and fraction lengths from zero to seven digits,
        /// including all boundary combinations of the scaling loop.
        /// </summary>
        [Fact]
        public void TryParseEfDateTimeFast_ShouldMatchGeneralParse_WhenSweepingDatesAndFractions()
        {
            var random = new Random(20251219);
            var checkedCount = 0;
            for (var i = 0; i < 2000; i++)
            {
                var year = random.Next(1, 10000);
                var month = random.Next(1, 13);
                var day = random.Next(1, DateTime.DaysInMonth(year, month) + 1);
                var hour = random.Next(0, 24);
                var minute = random.Next(0, 60);
                var second = random.Next(0, 60);
                var fracLength = random.Next(0, 8); // 0 means no fraction part at all
                var text = $"{year:D4}-{month:D2}-{day:D2} {hour:D2}:{minute:D2}:{second:D2}";
                if (fracLength > 0)
                {
                    var digits = new char[fracLength];
                    for (var d = 0; d < fracLength; d++)
                    {
                        digits[d] = (char)('0' + random.Next(0, 10));
                    }
                    text += "." + new string(digits);
                }

                var fastOk = SqliteAccountRawReader.TryParseEfDateTimeFast(text, out var fastValue);
                var generalOk = TryParseGeneral(text, out var generalValue);
                Assert.True(generalOk, $"general parse should accept generated input '{text}'");
                Assert.True(fastOk, $"fast path should accept generated input '{text}'");
                Assert.Equal(generalValue.Ticks, fastValue.Ticks);
                Assert.Equal(generalValue.Kind, fastValue.Kind);
                checkedCount++;
            }
            Assert.Equal(2000, checkedCount);
        }

        /// <summary>
        /// Verifies that the fraction scaling of the fast path (first digit is worth 1,000,000
        /// ticks, each further digit one decimal power less) matches the general parse for every
        /// single digit position and every digit value.
        /// </summary>
        [Fact]
        public void TryParseEfDateTimeFast_ShouldScaleFractions_WhenDigitPositionAndValueVary()
        {
            for (var position = 0; position < 7; position++)
            {
                for (var digit = 0; digit <= 9; digit++)
                {
                    var digits = new char[7];
                    for (var i = 0; i < 7; i++)
                    {
                        digits[i] = '0';
                    }
                    digits[position] = (char)('0' + digit);
                    // vary the length so trailing-zero trimming cannot hide a scaling error
                    var length = position + 1;
                    var text = "2025-06-15 12:00:00." + new string(digits, 0, length);

                    var fastOk = SqliteAccountRawReader.TryParseEfDateTimeFast(text, out var fastValue);
                    var generalOk = TryParseGeneral(text, out var generalValue);
                    Assert.True(fastOk, $"fast path should accept '{text}'");
                    Assert.True(generalOk, $"general parse should accept '{text}'");
                    var expectedTicks = digit * (long)Math.Pow(10, 6 - position);
                    Assert.Equal(expectedTicks, fastValue.Ticks % TimeSpan.TicksPerSecond);
                    Assert.Equal(generalValue.Ticks, fastValue.Ticks);
                }
            }
        }

        /// <summary>
        /// Verifies that the combined raw parse agrees with the pure general parse even on the
        /// canonical inputs — the fast path must be a transparent acceleration, never a semantic
        /// deviation, in both directions of the comparison.
        /// </summary>
        [Fact]
        public void TryParseDateTimeRaw_ShouldMatchGeneralParse_WhenFormatIsCanonical()
        {
            foreach (var text in CanonicalFormats())
            {
                var rawOk = SqliteAccountRawReader.TryParseDateTimeRaw(text, out var rawValue);
                var generalOk = TryParseGeneral(text, out var generalValue);
                Assert.Equal(generalOk, rawOk);
                Assert.Equal(generalValue.Ticks, rawValue.Ticks);
                Assert.Equal(generalValue.Kind, rawValue.Kind);
            }
        }
    }
}
