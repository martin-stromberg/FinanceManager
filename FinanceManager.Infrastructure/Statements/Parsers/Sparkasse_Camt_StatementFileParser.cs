using FinanceManager.Application.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Extensions.Logging;
using System.Xml;
using System.Xml.Linq;

namespace FinanceManager.Infrastructure.Statements.Parsers
{
    /// <summary>
    /// Statement file parser for Sparkasse camt.052 archives (<see cref="Sparkasse_Camt_StatementFile"/>).
    /// </summary>
    /// <remarks>
    /// The parser consumes the typed <see cref="Sparkasse_Camt_StatementFile.XmlEntries"/> channel
    /// (not <see cref="IStatementFile.ReadContent"/> - the byte channel lets
    /// <see cref="System.Xml.XmlReader"/> honor each document's BOM and <c>encoding</c> declaration).
    /// Every archive entry is parsed as XML under the hardened
    /// <see cref="SparkasseCamtFormat.SafeXmlReaderSettings"/>; entries that do not satisfy the camt
    /// document signature are skipped (the file-type recognition only demanded at least one camt
    /// document). Each <c>Rpt</c> is grouped by its account identifier (<c>Acct/Id/IBAN</c>, with
    /// <c>Acct/Id/Othr/Id</c> as fallback) so one uploaded archive yields one
    /// <see cref="StatementParseResult"/> per account in order of first appearance. Only booked
    /// (<c>BOOK</c>) entries become movements. The failure semantics are all-or-nothing - a single
    /// structural violation (broken XML, a report without <c>Acct/Id</c>, a booked entry with a
    /// missing/unparseable mandatory field) rejects the whole archive instead of producing a partial
    /// result, while non-booked entries, foreign XML entries and absent optional blocks only affect
    /// the entry or field they belong to.
    /// </remarks>
    public class Sparkasse_Camt_StatementFileParser : BaseStatementFileParser
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_Camt_StatementFileParser"/> class.
        /// </summary>
        /// <param name="logger">Logger instance for logging parser operations and errors.</param>
        public Sparkasse_Camt_StatementFileParser(ILogger<Sparkasse_Camt_StatementFileParser> logger) : base(logger)
        {
        }

        /// <summary>
        /// Parses the specified camt.052 archive and returns one <see cref="StatementParseResult"/>
        /// per account identified by <c>Rpt/Acct/Id/IBAN</c> (or the <c>Othr/Id</c> fallback).
        /// </summary>
        /// <param name="statementFile">The statement file to parse. Cannot be null.</param>
        /// <returns>
        /// The parse results in order of first account appearance, or <see langword="null"/> when the
        /// file is of a foreign type, contains a structural violation or yields no booked movements at
        /// all (an empty draft is never produced).
        /// </returns>
        public override IReadOnlyList<StatementParseResult>? Parse(IStatementFile statementFile)
        {
            if (statementFile is not Sparkasse_Camt_StatementFile camtFile)
            {
                return null;
            }

            try
            {
                return ParseInternal(camtFile);
            }
            catch (Exception ex)
            {
                LogError(ex, "Sparkasse camt.052 statement archive could not be parsed.");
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

        private IReadOnlyList<StatementParseResult>? ParseInternal(Sparkasse_Camt_StatementFile camtFile)
        {
            var accountOrder = new List<string>();
            var groupsByAccount = new Dictionary<string, CamtAccountGroup>(StringComparer.Ordinal);

            foreach (var archiveEntry in camtFile.XmlEntries)
            {
                XDocument document;
                using (var stream = new MemoryStream(archiveEntry.Content, writable: false))
                using (var reader = XmlReader.Create(stream, SparkasseCamtFormat.SafeXmlReaderSettings))
                {
                    document = XDocument.Load(reader);
                }

                var root = document.Root;
                if (root is null || !SparkasseCamtFormat.IsCamtDocumentElement(root))
                {
                    // The recognition only demanded at least one camt document - other XML entries are
                    // tolerated and skipped.
                    LogInformation($"Archive entry '{SparkasseCamtFormat.SanitizeForLog(archiveEntry.Name)}' is no camt.052 document and is skipped.");
                    continue;
                }

                var reportRoot = SparkasseCamtFormat.Child(root, SparkasseCamtFormat.ReportRootElementName);
                foreach (var reportElement in SparkasseCamtFormat.Children(reportRoot, "Rpt"))
                {
                    if (!SparkasseCamtFormat.TryParseReport(reportElement, out var report) || report is null)
                    {
                        LogWarning($"Archive entry '{SparkasseCamtFormat.SanitizeForLog(archiveEntry.Name)}' contains a structurally invalid report; rejecting the archive.");
                        return null;
                    }

                    if (!groupsByAccount.TryGetValue(report.AccountIdentifier, out var group))
                    {
                        group = new CamtAccountGroup(report.AccountIdentifier, report.Iban);
                        groupsByAccount.Add(report.AccountIdentifier, group);
                        accountOrder.Add(report.AccountIdentifier);
                    }

                    foreach (var ntry in report.Entries)
                    {
                        group.Movements.Add(new StatementMovement
                        {
                            BookingDate = ntry.BookingDate,
                            ValutaDate = ntry.ValutaDate,
                            Amount = ntry.Amount,
                            CurrencyCode = ntry.CurrencyCode,
                            Subject = ntry.Subject,
                            Counterparty = ntry.Counterparty,
                            PostingDescription = ntry.PostingDescription,
                            IsPreview = false,
                            IsError = false
                        });
                    }

                    if (report.PeriodStart is not null && (group.PeriodStart is null || report.PeriodStart < group.PeriodStart))
                    {
                        group.PeriodStart = report.PeriodStart;
                    }

                    if (report.PeriodEnd is not null && (group.PeriodEnd is null || report.PeriodEnd > group.PeriodEnd))
                    {
                        group.PeriodEnd = report.PeriodEnd;
                    }
                }
            }

            return BuildResults(accountOrder, groupsByAccount);
        }

        /// <summary>
        /// Builds one <see cref="StatementParseResult"/> per account in first-appearance order and
        /// assigns continuous one-based <see cref="StatementMovement.EntryNumber"/> values within each
        /// account. The header carries the account IBAN (or <see langword="null"/> under the
        /// <c>Othr/Id</c> fallback - the assignment dialog then takes over), the grouping identifier
        /// as account number (the IBAN doubles as account number, following the CSV precedent), no
        /// bank code (camt.052 carries no BLZ - the servicer's <c>Othr/Id</c> is a VAT id, the BIC is
        /// not a bank code) and the earliest/latest <c>Bal</c> dates as the period.
        /// </summary>
        /// <param name="accountOrder">The account identifiers in order of first appearance.</param>
        /// <param name="groupsByAccount">The collected movements per account identifier.</param>
        /// <returns>The parse results, or <see langword="null"/> when no booked movements were
        /// collected at all.</returns>
        private static IReadOnlyList<StatementParseResult>? BuildResults(
            IReadOnlyList<string> accountOrder,
            IReadOnlyDictionary<string, CamtAccountGroup> groupsByAccount)
        {
            var results = new List<StatementParseResult>(accountOrder.Count);
            foreach (var account in accountOrder)
            {
                var group = groupsByAccount[account];
                if (group.Movements.Count == 0)
                {
                    continue;
                }

                for (var index = 0; index < group.Movements.Count; index++)
                {
                    group.Movements[index].EntryNumber = index + 1;
                }

                var header = new StatementHeader
                {
                    IBAN = group.Iban,
                    AccountNumber = group.AccountIdentifier,
                    BankCode = null,
                    PeriodStart = group.PeriodStart,
                    PeriodEnd = group.PeriodEnd,
                    Description = string.Empty
                };
                results.Add(new StatementParseResult(header, group.Movements));
            }

            return results.Count == 0 ? null : results;
        }

        /// <summary>
        /// Accumulates the movements and period dates of all reports belonging to one account.
        /// </summary>
        /// <param name="accountIdentifier">The grouping key (<c>Acct/Id/IBAN</c> or
        /// <c>Acct/Id/Othr/Id</c>).</param>
        /// <param name="iban">The account IBAN, or <see langword="null"/> under the
        /// <c>Othr/Id</c> fallback.</param>
        /// <returns>The result.</returns>
        private sealed class CamtAccountGroup(string accountIdentifier, string? iban)
        {
            /// <summary>Gets the grouping key of the account.</summary>
            internal string AccountIdentifier { get; } = accountIdentifier;

            /// <summary>Gets the account IBAN, or <see langword="null"/> under the
            /// <c>Othr/Id</c> fallback.</summary>
            internal string? Iban { get; } = iban;

            /// <summary>Gets the collected booked movements of the account in document order.</summary>
            internal List<StatementMovement> Movements { get; } = [];

            /// <summary>Gets or sets the earliest <c>Bal</c> date seen for the account.</summary>
            internal DateTime? PeriodStart { get; set; }

            /// <summary>Gets or sets the latest <c>Bal</c> date seen for the account.</summary>
            internal DateTime? PeriodEnd { get; set; }
        }
    }
}
