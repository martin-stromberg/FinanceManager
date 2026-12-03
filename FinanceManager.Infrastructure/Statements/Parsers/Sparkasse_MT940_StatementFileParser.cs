using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Extensions.Logging;
using System.Text;

namespace FinanceManager.Infrastructure.Statements.Parsers
{
    /// <summary>
    /// Statement file parser for Sparkasse MT940 (SWIFT) text exports (<see cref="Sparkasse_MT940_StatementFile"/>).
    /// </summary>
    /// <remarks>
    /// The parser aggregates the physical lines into logical tags (continuation lines are joined without a
    /// separator so <c>:86:</c> subfields wrapped in the middle of a token are reconstructed exactly),
    /// decomposes the <c>:61:</c> statement lines and their <c>:86:</c> remittance information and merges
    /// all <c>:20:</c> day blocks of a file into a single <see cref="StatementParseResult"/> - one uploaded
    /// export yields one statement draft. The <c>?20</c>ff. purpose subfields are concatenated without
    /// trimming so <see cref="StatementMovement.Subject"/> stays byte-identical to the
    /// <c>Verwendungszweck</c> column of the Sparkasse CSV exports - a prerequisite of the cross-format
    /// duplicate detection (booking date + subject + amount). When the <c>:25:</c> account identification
    /// does not already carry an IBAN, a German IBAN is derived from <c>BLZ/Kontonummer</c> via the mod-97
    /// procedure for the automatic account assignment.
    /// </remarks>
    public class Sparkasse_MT940_StatementFileParser : BaseStatementFileParser
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_MT940_StatementFileParser"/> class.
        /// </summary>
        /// <param name="logger">Logger instance for logging parser operations and errors.</param>
        public Sparkasse_MT940_StatementFileParser(ILogger<Sparkasse_MT940_StatementFileParser> logger) : base(logger)
        {
        }

        /// <summary>
        /// Parses the specified statement file and returns a single <see cref="StatementParseResult"/>
        /// containing the movements of all day blocks in file order.
        /// </summary>
        /// <param name="statementFile">The statement file to parse. Cannot be null.</param>
        /// <returns>
        /// A list with the single parse result, or <see langword="null"/> when the file is of a foreign
        /// type, contains a structural violation (content outside any tag, a <c>:61:</c> before the first
        /// <c>:25:</c>, a malformed <c>:61:</c>) or yields no booked movements. The failure semantics are
        /// all-or-nothing: a single damaged statement line rejects the whole file instead of producing a
        /// partial result, while skippable content (<c>EC</c>/<c>ED</c> marks, non-<c>N</c> transaction
        /// codes, balance and meta tags, a <c>:86:</c> without <c>:61:</c>, missing optional subfields)
        /// only affects the single line or field it belongs to.
        /// </returns>
        public override IReadOnlyList<StatementParseResult>? Parse(IStatementFile statementFile)
        {
            if (statementFile is not Sparkasse_MT940_StatementFile)
            {
                return null;
            }

            try
            {
                return ParseInternal(statementFile);
            }
            catch (Exception ex)
            {
                LogError(ex, "Sparkasse MT940 statement file could not be parsed.");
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
            var blocks = AggregateBlocks(statementFile);
            if (blocks is null)
            {
                return null;
            }

            var movements = new List<StatementMovement>();
            string? accountIdentification = null;
            var hasTag25 = false;
            DateTime? periodStart = null;
            DateTime? periodEnd = null;

            foreach (var block in blocks)
            {
                string? blockCurrency = null;
                StatementMovement? pendingMovement = null;
                string? skippedTag61Reason = null;
                foreach (var tag in block)
                {
                    switch (tag.Name)
                    {
                        case "20":
                        case "28C":
                            break;
                        case "25":
                            hasTag25 = true;
                            if (accountIdentification is null)
                            {
                                accountIdentification = tag.Content.Trim();
                            }
                            else if (!string.Equals(accountIdentification, tag.Content.Trim(), StringComparison.OrdinalIgnoreCase))
                            {
                                LogWarning($"The MT940 file carries deviating :25: account identifications ('{accountIdentification}' vs. '{tag.Content.Trim()}'); the first one is used for the statement header.");
                            }

                            break;
                        case "60F":
                        case "60M":
                            pendingMovement = null;
                            if (SparkasseMt940Format.TryParseBalanceTag(tag.Content, out var openingDate, out var currencyCode))
                            {
                                periodStart ??= openingDate;
                                blockCurrency = currencyCode ?? blockCurrency;
                            }
                            else
                            {
                                LogWarning($"The MT940 balance tag ':{tag.Name}:{tag.Content}' could not be parsed; currency and period information are skipped for it.");
                            }

                            break;
                        case "61":
                            pendingMovement = null;
                            skippedTag61Reason = null;
                            if (!hasTag25)
                            {
                                LogWarning("The MT940 file contains a :61: statement line before any :25: account identification; rejecting the file.");
                                return null;
                            }

                            if (!SparkasseMt940Format.TryParseStatementLine61(tag.Content, out var line) || line is null)
                            {
                                LogWarning($"The MT940 statement line ':61:{tag.Content}' is malformed; rejecting the file.");
                                return null;
                            }

                            if (!line.ProducesMovement)
                            {
                                skippedTag61Reason = $"mark or transaction code '{line.TransactionCode}'";
                                LogInformation($"The MT940 statement line ':61:{tag.Content}' carries no booked movement ({skippedTag61Reason}) and is skipped.");
                                break;
                            }

                            pendingMovement = new StatementMovement
                            {
                                BookingDate = line.BookingDate,
                                ValutaDate = line.ValutaDate,
                                Amount = line.Amount,
                                CurrencyCode = blockCurrency,
                                Subject = string.Empty,
                                IsPreview = false,
                                IsError = false
                            };
                            movements.Add(pendingMovement);
                            break;
                        case "86":
                            if (pendingMovement is null)
                            {
                                if (skippedTag61Reason is not null)
                                {
                                    LogWarning($"The MT940 remittance tag ':86:{tag.Content}' belongs to a :61: statement line that was skipped ({skippedTag61Reason}) and is ignored.");
                                }
                                else
                                {
                                    LogWarning($"The MT940 remittance tag ':86:{tag.Content}' has no preceding :61: statement line in its block and is ignored.");
                                }

                                break;
                            }

                            var remittance = SparkasseMt940Format.ParseTag86(tag.Content);
                            pendingMovement.Subject = remittance.Subject;
                            pendingMovement.PostingDescription = remittance.PostingDescription;
                            pendingMovement.Counterparty = remittance.Counterparty;
                            break;
                        case "62F":
                        case "62M":
                            pendingMovement = null;
                            if (SparkasseMt940Format.TryParseBalanceTag(tag.Content, out var closingDate, out _))
                            {
                                periodEnd = closingDate;
                            }
                            else
                            {
                                LogWarning($"The MT940 balance tag ':{tag.Name}:{tag.Content}' could not be parsed; period information is skipped for it.");
                            }

                            break;
                        case "64":
                        case "65":
                            pendingMovement = null;
                            break;
                        default:
                            break;
                    }
                }
            }

            return BuildResult(movements, accountIdentification, periodStart, periodEnd);
        }

        /// <summary>
        /// Aggregates the physical lines into blocks of logical tags: a tag starts with a
        /// <c>:NN:</c>-prefixed line, every following non-tag line is joined to the running tag content
        /// without a separator, and a lone <c>-</c> line terminates the block.
        /// </summary>
        /// <param name="statementFile">The loaded statement file.</param>
        /// <returns>
        /// The blocks in file order, or <see langword="null"/> when content appears outside any tag
        /// (before the first tag or after a block terminator) - a structural violation that rejects the
        /// file. Blank lines are skipped globally.
        /// </returns>
        private List<List<StatementTag>>? AggregateBlocks(IStatementFile statementFile)
        {
            var blocks = new List<List<StatementTag>>();
            var currentBlock = new List<StatementTag>();
            string? openTagName = null;
            var openTagContent = new StringBuilder();

            void FlushTag()
            {
                if (openTagName is not null)
                {
                    currentBlock.Add(new StatementTag(openTagName, openTagContent.ToString()));
                    openTagName = null;
                    openTagContent.Clear();
                }
            }

            void FlushBlock()
            {
                FlushTag();
                if (currentBlock.Count > 0)
                {
                    blocks.Add(currentBlock);
                    currentBlock = new List<StatementTag>();
                }
            }

            foreach (var line in statementFile.ReadContent())
            {
                if (SparkasseCsvFormat.IsBlankLine(line))
                {
                    continue;
                }

                if (SparkasseMt940Format.IsBlockEnd(line))
                {
                    FlushBlock();
                    continue;
                }

                if (SparkasseMt940Format.TryParseTag(line, out var tagName, out var tagContent))
                {
                    FlushTag();
                    openTagName = tagName;
                    openTagContent.Append(tagContent);
                    continue;
                }

                if (openTagName is null)
                {
                    LogWarning("The MT940 file contains content outside any tag; rejecting the file.");
                    return null;
                }

                openTagContent.Append(line);
            }

            FlushBlock();
            return blocks;
        }

        /// <summary>
        /// Builds the single <see cref="StatementParseResult"/> of the file: movements in file order with
        /// continuous one-based <see cref="StatementMovement.EntryNumber"/> values and a header carrying the
        /// raw <c>:25:</c> account identification, the bank code part before <c>/</c>, the mod-97 derived
        /// (or adopted) IBAN and the period dates of the first <c>:60:</c> and the last <c>:62:</c> tag.
        /// </summary>
        /// <param name="movements">The collected movements of all blocks.</param>
        /// <param name="accountIdentification">The first <c>:25:</c> value, or <see langword="null"/> when no such tag was present.</param>
        /// <param name="periodStart">The date of the first parseable <c>:60:</c> balance tag.</param>
        /// <param name="periodEnd">The date of the last parseable <c>:62:</c> balance tag.</param>
        /// <returns>The result list, or <see langword="null"/> when no booked movements were collected.</returns>
        private IReadOnlyList<StatementParseResult>? BuildResult(
            IReadOnlyList<StatementMovement> movements,
            string? accountIdentification,
            DateTime? periodStart,
            DateTime? periodEnd)
        {
            if (movements.Count == 0)
            {
                return null;
            }

            for (var index = 0; index < movements.Count; index++)
            {
                movements[index].EntryNumber = index + 1;
            }

            string? iban = null;
            string? bankCode = null;
            if (!string.IsNullOrEmpty(accountIdentification))
            {
                if (SparkasseMt940Format.TryDeriveGermanIban(accountIdentification, out var derivedIban))
                {
                    iban = derivedIban;
                }
                else
                {
                    LogWarning($"The :25: account identification '{accountIdentification}' yields no derivable IBAN; the draft header falls back to the raw account number.");
                }

                var slashIndex = accountIdentification.IndexOf('/');
                if (slashIndex > 0)
                {
                    bankCode = accountIdentification.Substring(0, slashIndex);
                }
            }

            var header = new StatementHeader
            {
                AccountNumber = accountIdentification ?? string.Empty,
                BankCode = bankCode,
                IBAN = iban,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                Description = string.Empty
            };
            return new List<StatementParseResult> { new(header, movements) };
        }

        /// <summary>
        /// A logical SWIFT tag: name (e.g. <c>20</c>, <c>60F</c>, <c>86</c>) plus its complete content with
        /// all physical continuation lines already joined without a separator.
        /// </summary>
        /// <param name="Name">The tag name between the colons.</param>
        /// <param name="Content">The raw tag content.</param>
        /// <returns>The result.</returns>
        private sealed record StatementTag(string Name, string Content);
    }
}
