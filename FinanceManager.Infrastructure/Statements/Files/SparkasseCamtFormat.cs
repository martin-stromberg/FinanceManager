using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Single source of the container signature, the archive safety limits, the hardened XML reader
    /// settings and the LocalName-based field extraction helpers for ISO 20022 camt.052 statement
    /// archives (one XML document per booking day inside a ZIP container, e.g. the Sparkasse
    /// <c>camt52v2Booked</c>/<c>camt52v8Booked</c> exports). The recognition is generic - it is driven
    /// solely by the ZIP signature plus the <c>camt.052.001.*</c> namespace and the
    /// <c>BkToCstmrAcctRpt</c> root structure and is not bound to a specific institution, BIC or bank
    /// code.
    /// </summary>
    internal static class SparkasseCamtFormat
    {
        /// <summary>
        /// Upper bound for the compressed archive size in bytes (10 MB). Mirrors the upload ceiling
        /// (<c>RequestSizeLimit(10_000_000)</c> / <c>MassImportOptions.MaxBytesPerFile</c>) so larger
        /// archives never reach the importer anyway; the check additionally pins the contract on the
        /// file type itself.
        /// </summary>
        internal const long MaxCompressedZipBytes = 10_000_000;

        /// <summary>
        /// Upper bound for the number of archive entries. The export carries one XML document per
        /// booking day, so 400 entries cover more than 13 months of daily reports - far beyond every
        /// plausible export period (the evidenced archives contain 3).
        /// </summary>
        internal const int MaxZipEntries = 400;

        /// <summary>
        /// Upper bound for the uncompressed size of a single archive entry in bytes (10 MB). Evidenced
        /// daily reports are about 2 KB; even very busy booking days stay far below this cap.
        /// </summary>
        internal const long MaxUncompressedBytesPerEntry = 10_000_000;

        /// <summary>
        /// Absolute zip-bomb ceiling for the summed uncompressed size of all archive entries
        /// (50 MB) - the per-entry compression ratio alone would allow up to 250 MB.
        /// </summary>
        internal const long MaxTotalUncompressedBytes = 50_000_000;

        /// <summary>
        /// Maximum accepted compression ratio per entry (uncompressed/compressed), applied only when
        /// <see cref="ZipArchiveEntry.CompressedLength"/> is greater than zero. Same value as the backup
        /// restore hardening (the evidenced archives sit at about 2.3).
        /// </summary>
        internal const double MaxCompressionRatio = 25;

        /// <summary>
        /// The ISO 20022 namespace prefix every recognized document root must carry. The prefix match
        /// is deliberately version tolerant - <c>camt.052.001.02</c> and <c>camt.052.001.08</c> are
        /// evidenced, other versions are neither required nor excluded. camt.053/.054/.055 use a
        /// different prefix and are rejected structurally.
        /// </summary>
        internal const string CamtNamespacePrefix = "urn:iso:std:iso:20022:tech:xsd:camt.052.001.";

        /// <summary>
        /// Local name of the mandatory bank-to-customer report element directly below the
        /// <c>Document</c> root. <c>Document</c> alone is the generic ISO 20022 container; the report
        /// node separates camt.052 bank-to-customer reports from other XML in the same namespace space.
        /// </summary>
        internal const string ReportRootElementName = "BkToCstmrAcctRpt";

        /// <summary>
        /// The transaction status token marking a booked (<c>BOOK</c>) entry. Entries with any other
        /// status (e.g. <c>PDNG</c> pending) are skipped, not imported.
        /// </summary>
        internal const string BookedStatusCode = "BOOK";

        /// <summary>
        /// The proprietary reference type that carries the bank's movement id used as
        /// <see cref="FinanceManager.Application.Statements.StatementMovement.Subject"/>.
        /// </summary>
        internal const string FiUmsatzIdType = "FI-UMSATZ-ID";

        /// <summary>
        /// The hardened <see cref="XmlReaderSettings"/> used for every parse of user-uploaded camt XML:
        /// DTDs are prohibited and the resolver is disabled - this is the first user-controlled XML
        /// processed in the project and must be immune against XXE and entity-expansion attacks.
        /// <see cref="XmlReaderSettings.MaxCharactersFromEntities"/> stays <c>0</c>, which is the
        /// unbounded default (not a zero cap) - moot here because prohibited DTDs cannot declare
        /// entities in the first place. The settings instance is immutable after initialization
        /// and safe to share across readers.
        /// </summary>
        internal static XmlReaderSettings SafeXmlReaderSettings { get; } = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0
        };

        /// <summary>
        /// Cheap prefix gate: a ZIP container starts with the bytes <c>PK</c> (<c>0x50 0x4B</c>). This
        /// rejects every non-archive upload before <see cref="ZipArchive"/> is even touched; a
        /// <c>PK</c> prefix that <see cref="ZipArchive"/> cannot open is rejected later by
        /// <see cref="TryExtractEntries"/>.
        /// </summary>
        /// <param name="fileBytes">The raw file bytes. May be empty.</param>
        /// <returns><see langword="true"/> when the first two bytes are <c>PK</c>; otherwise
        /// <see langword="false"/>.</returns>
        internal static bool HasZipSignature(byte[] fileBytes)
            => fileBytes.Length >= 2 && fileBytes[0] == 0x50 && fileBytes[1] == 0x4B;

        /// <summary>
        /// Opens the byte array as a ZIP archive, validates the metadata of <em>all</em> entries before
        /// the first byte is decompressed and then extracts each entry with a bounded copy plus an
        /// actual-vs-declared size check (the <c>CopyBounded</c> pattern of the backup restore).
        /// </summary>
        /// <param name="zipBytes">The archive bytes; must already satisfy <see cref="HasZipSignature"/>
        /// and be non-empty.</param>
        /// <param name="entries">When the method returns <see langword="true"/>, the extracted entries
        /// in archive order; otherwise <see langword="null"/>.</param>
        /// <returns>
        /// <see langword="true"/> when the archive is within all limits and every entry could be
        /// extracted; otherwise <see langword="false"/>. Violations never surface as exceptions -
        /// "not recognized" is the statement-file convention, so a malformed or hostile archive simply
        /// fails the recognition.
        /// </returns>
        /// <remarks>
        /// Rejections: archives larger than <see cref="MaxCompressedZipBytes"/>; empty archives or
        /// archives with more than <see cref="MaxZipEntries"/> entries; any entry whose name is not a
        /// flat <c>*.xml</c> file name (banishes traversal segments, directories, nested ZIPs and every
        /// non-XML payload); negative size metadata; an entry larger than
        /// <see cref="MaxUncompressedBytesPerEntry"/>; a compression ratio above
        /// <see cref="MaxCompressionRatio"/>; a declared total above <see cref="MaxTotalUncompressedBytes"/>;
        /// and any mismatch between the declared and the actually extracted entry size.
        /// <see cref="InvalidDataException"/> is caught around the whole operation because
        /// <see cref="ZipArchive.Entries"/>, the size metadata and <see cref="ZipArchiveEntry.Open()"/>
        /// can all throw it (e.g. truncated archives or unsupported compression methods).
        /// </remarks>
        internal static bool TryExtractEntries(byte[] zipBytes, out IReadOnlyList<CamtArchiveEntry>? entries)
        {
            entries = null;
            if (zipBytes.Length > MaxCompressedZipBytes)
            {
                return false;
            }

            try
            {
                using var stream = new MemoryStream(zipBytes, writable: false);
                using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
                if (zip.Entries.Count == 0 || zip.Entries.Count > MaxZipEntries)
                {
                    return false;
                }

                // Validate the metadata of all entries before decompressing a single byte.
                long totalUncompressed = 0;
                foreach (var entry in zip.Entries)
                {
                    if (!IsAllowedEntryName(entry.FullName)
                        || entry.CompressedLength < 0
                        || entry.Length < 0
                        || entry.Length > MaxUncompressedBytesPerEntry)
                    {
                        return false;
                    }

                    if (entry.CompressedLength > 0
                        && entry.Length / (double)entry.CompressedLength > MaxCompressionRatio)
                    {
                        return false;
                    }

                    totalUncompressed += entry.Length;
                    if (totalUncompressed > MaxTotalUncompressedBytes)
                    {
                        return false;
                    }
                }

                var extracted = new List<CamtArchiveEntry>(zip.Entries.Count);
                foreach (var entry in zip.Entries)
                {
                    using var entryStream = entry.Open(FileAccess.Read);
                    using var output = new MemoryStream();
                    if (!CopyBounded(entryStream, output, MaxUncompressedBytesPerEntry))
                    {
                        return false;
                    }

                    if (output.Length != entry.Length)
                    {
                        return false;
                    }

                    extracted.Add(new CamtArchiveEntry(entry.FullName, output.ToArray()));
                }

                entries = extracted;
                return true;
            }
            catch (InvalidDataException)
            {
                entries = null;
                return false;
            }
        }

        /// <summary>
        /// Checks a single XML payload for the camt.052 recognition signature: the root element must be
        /// <c>Document</c> in a <c>camt.052.001.*</c> namespace and its first child element must be
        /// <see cref="ReportRootElementName"/>. Only a peek down to depth 1 is performed - no full
        /// document scan.
        /// </summary>
        /// <param name="content">The raw XML bytes of one archive entry.</param>
        /// <returns><see langword="true"/> when the signature matches; otherwise
        /// <see langword="false"/> (including malformed XML and parsing exceptions).</returns>
        internal static bool IsCamtDocument(byte[] content)
        {
            try
            {
                using var stream = new MemoryStream(content, writable: false);
                using var reader = XmlReader.Create(stream, SafeXmlReaderSettings);
                reader.MoveToContent();
                if (reader.NodeType != XmlNodeType.Element
                    || reader.LocalName != "Document"
                    || !reader.NamespaceURI.StartsWith(CamtNamespacePrefix, StringComparison.Ordinal))
                {
                    return false;
                }

                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.Depth == 1)
                    {
                        return reader.LocalName == ReportRootElementName;
                    }

                    if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == 0)
                    {
                        return false;
                    }
                }

                return false;
            }
            catch (XmlException)
            {
                return false;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        /// <summary>
        /// Checks an already parsed element for the camt.052 recognition signature - the element must
        /// be a <c>Document</c> root in a <c>camt.052.001.*</c> namespace whose first child element is
        /// <see cref="ReportRootElementName"/>, the same rule the streaming peek of
        /// <see cref="IsCamtDocument(byte[])"/> applies. Used by the parser to skip foreign XML
        /// entries inside an otherwise recognized archive.
        /// </summary>
        /// <param name="root">The candidate document root element.</param>
        /// <returns><see langword="true"/> when the signature matches; otherwise
        /// <see langword="false"/>.</returns>
        internal static bool IsCamtDocumentElement(XElement root)
            => root.Name.LocalName == "Document"
               && root.Name.NamespaceName.StartsWith(CamtNamespacePrefix, StringComparison.Ordinal)
               && root.Elements().FirstOrDefault()?.Name.LocalName == ReportRootElementName;

        /// <summary>
        /// Parses a single <c>Rpt</c> element of a camt.052 report into a <see cref="CamtReport"/>:
        /// account identification (<c>Acct/Id/IBAN</c> with the <c>Acct/Id/Othr/Id</c> fallback -
        /// a present-but-empty <c>IBAN</c> counts as absent),
        /// balance dates for the period fields and all booked (<see cref="BookedStatusCode"/>) entries.
        /// </summary>
        /// <param name="reportElement">The <c>Rpt</c> element to parse.</param>
        /// <param name="report">When the method returns <see langword="true"/>, the parsed report
        /// (the <see cref="CamtReport.Entries"/> list may legitimately be empty when the report carries
        /// only non-booked entries).</param>
        /// <returns>
        /// <see langword="true"/> when the report is structurally sound; <see langword="false"/> on a
        /// structural violation that must reject the whole archive: a report without
        /// <c>Acct/Id</c>, or a booked entry with a missing/unparseable <c>BookgDt</c>,
        /// <c>Amt</c>, <c>CdtDbtInd</c> or a present-but-unparseable <c>ValDt</c>.
        /// </returns>
        /// <remarks>
        /// Field rules: <c>BookgDt/Dt</c> (ISO <c>JJJJ-MM-TT</c>) → booking date; a missing
        /// <c>ValDt</c> falls back to the booking date; <c>CdtDbtInd</c> <c>CRDT</c>/<c>DBIT</c> sets
        /// the amount sign; <c>Ccy</c> falls back to <c>Acct/Ccy</c> and may stay unset
        /// (<see cref="CamtNtry.CurrencyCode"/> is nullable); the subject comes from the first
        /// <c>Refs/Prtry</c> whose <c>Tp</c> is <see cref="FiUmsatzIdType"/>, else from
        /// <c>AcctSvcrRef</c> verbatim (including the literal <c>NONREF</c>), else
        /// <see langword="null"/>; the counterparty is the other side of the booking direction
        /// (<c>CRDT</c> → <c>Dbtr</c>, <c>DBIT</c> → <c>Cdtr</c>) with the first <c>Nm</c> descendant
        /// and the opposite party as fallback. Known limitation: only the <c>Dt</c> choice of the
        /// <c>DateAndDateTimeChoice</c> is read - a <c>DtTm</c> variant violates the date rule
        /// conservatively, and an optional <c>RvslInd</c> is not evaluated (both absent from the
        /// evidenced exports).
        /// </remarks>
        internal static bool TryParseReport(XElement reportElement, out CamtReport? report)
        {
            report = null;

            var accountId = Child(Child(reportElement, "Acct"), "Id");
            if (accountId is null)
            {
                return false;
            }

            var iban = Child(accountId, "IBAN")?.Value?.Trim();
            var otherId = Child(Child(accountId, "Othr"), "Id")?.Value?.Trim();
            // A present-but-empty or whitespace-only <IBAN/> counts as absent - the Othr/Id fallback must still apply.
            var accountIdentifier = string.IsNullOrWhiteSpace(iban) ? otherId : iban;
            if (string.IsNullOrWhiteSpace(accountIdentifier))
            {
                return false;
            }

            var accountCurrency = Child(Child(reportElement, "Acct"), "Ccy")?.Value;

            DateTime? periodStart = null;
            DateTime? periodEnd = null;
            foreach (var balance in Children(reportElement, "Bal"))
            {
                // Balance nodes never produce movements; their dates only feed the period fields and
                // are read tolerantly (unparseable values are skipped like malformed :60:/:62: tags).
                var dateText = Child(Child(balance, "Dt"), "Dt")?.Value;
                if (!TryParseIsoDate(dateText, out var balanceDate))
                {
                    continue;
                }

                if (periodStart is null || balanceDate < periodStart)
                {
                    periodStart = balanceDate;
                }

                if (periodEnd is null || balanceDate > periodEnd)
                {
                    periodEnd = balanceDate;
                }
            }

            var entries = new List<CamtNtry>();
            foreach (var ntry in Children(reportElement, "Ntry"))
            {
                if (!IsBookedEntry(ntry))
                {
                    continue;
                }

                if (!TryParseNtry(ntry, accountCurrency, out var parsed))
                {
                    return false;
                }

                entries.Add(parsed);
            }

            report = new CamtReport(accountIdentifier, string.IsNullOrWhiteSpace(iban) ? null : iban, entries, periodStart, periodEnd);
            return true;
        }

        /// <summary>
        /// Determines whether an <c>Ntry</c> element carries the booked status. Both evidenced shapes
        /// are covered: the version-2 text form <c>&lt;Sts&gt;BOOK&lt;/Sts&gt;</c> and the version-8
        /// wrapped form <c>&lt;Sts&gt;&lt;Cd&gt;BOOK&lt;/Cd&gt;&lt;/Sts&gt;</c> (the element value of a
        /// node concatenates descendant text, so one comparison handles both).
        /// </summary>
        /// <param name="ntry">The <c>Ntry</c> element.</param>
        /// <returns><see langword="true"/> when the entry status is <see cref="BookedStatusCode"/>
        /// (case-insensitive); otherwise <see langword="false"/>.</returns>
        internal static bool IsBookedEntry(XElement ntry)
            => string.Equals(Child(ntry, "Sts")?.Value, BookedStatusCode, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Returns the first direct child element with the given local name, ignoring namespaces -
        /// the single code path that covers the version-2/8 structural deviations.
        /// </summary>
        /// <param name="parent">The parent element; may be <see langword="null"/>.</param>
        /// <param name="localName">The local element name to find.</param>
        /// <returns>The first matching child, or <see langword="null"/>.</returns>
        internal static XElement? Child(XElement? parent, string localName)
            => parent?.Elements().FirstOrDefault(e => e.Name.LocalName == localName);

        /// <summary>
        /// Returns all direct child elements with the given local name, ignoring namespaces.
        /// </summary>
        /// <param name="parent">The parent element; may be <see langword="null"/>.</param>
        /// <param name="localName">The local element name to find.</param>
        /// <returns>The matching children in document order; an empty sequence when
        /// <paramref name="parent"/> is <see langword="null"/>.</returns>
        internal static IEnumerable<XElement> Children(XElement? parent, string localName)
            => parent?.Elements().Where(e => e.Name.LocalName == localName) ?? Enumerable.Empty<XElement>();

        /// <summary>
        /// Parses an ISO <c>JJJJ-MM-TT</c> date (the <c>Dt</c> choice of camt date elements).
        /// </summary>
        /// <param name="value">The raw element text; may be <see langword="null"/>.</param>
        /// <param name="result">When the method returns <see langword="true"/>, the parsed date.</param>
        /// <returns><see langword="true"/> when the value is a valid ISO date; otherwise
        /// <see langword="false"/>.</returns>
        internal static bool TryParseIsoDate(string? value, out DateTime result)
            => DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out result);

        private static bool TryParseNtry(XElement ntry, string? accountCurrency, out CamtNtry entry)
        {
            entry = null!;
            if (!TryParseIsoDate(Child(Child(ntry, "BookgDt"), "Dt")?.Value, out var bookingDate))
            {
                return false;
            }

            var valutaDate = bookingDate;
            var valutaElement = Child(ntry, "ValDt");
            if (valutaElement is not null
                && !TryParseIsoDate(Child(valutaElement, "Dt")?.Value, out valutaDate))
            {
                return false;
            }

            var amountElement = Child(ntry, "Amt");
            // ISO 20022 amounts are a plain invariant decimal: no thousands separators and no sign
            // (CdtDbtInd owns the direction) - NumberStyles.Number would silently parse "139,00" as
            // 13900 and "-139.00" as a negative that the DBIT sign would flip positive.
            if (amountElement is null
                || !decimal.TryParse(amountElement.Value,
                    NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                    CultureInfo.InvariantCulture, out var amount))
            {
                return false;
            }

            var creditDebit = Child(ntry, "CdtDbtInd")?.Value;
            int sign;
            if (string.Equals(creditDebit, "CRDT", StringComparison.OrdinalIgnoreCase))
            {
                sign = 1;
            }
            else if (string.Equals(creditDebit, "DBIT", StringComparison.OrdinalIgnoreCase))
            {
                sign = -1;
            }
            else
            {
                return false;
            }

            var currencyCode = amountElement.Attribute("Ccy")?.Value;
            if (string.IsNullOrEmpty(currencyCode))
            {
                currencyCode = accountCurrency;
            }

            entry = new CamtNtry(
                bookingDate,
                valutaDate,
                sign * amount,
                string.IsNullOrEmpty(currencyCode) ? null : currencyCode,
                ExtractSubject(ntry),
                ExtractCounterparty(ntry, sign),
                Child(ntry, "AddtlNtryInf")?.Value);
            return true;
        }

        /// <summary>
        /// Deterministic subject rule: the first <c>NtryDtls/TxDtls/Refs/Prtry</c> whose <c>Tp</c>
        /// equals <see cref="FiUmsatzIdType"/> wins (its <c>Ref</c>); otherwise
        /// <c>Ntry/AcctSvcrRef</c> verbatim; otherwise <see langword="null"/>. camt.052 carries no
        /// <c>EndToEndId</c>/<c>MREF</c>/<c>CRED</c> tokens, so byte equality with the CSV/MT940
        /// subjects is impossible by design - the archive-internal determinism alone feeds the
        /// re-upload duplicate detection.
        /// </summary>
        /// <param name="ntry">The <c>Ntry</c> element.</param>
        /// <returns>The subject value, or <see langword="null"/> when neither source is present.</returns>
        private static string? ExtractSubject(XElement ntry)
        {
            var refs = Children(Child(ntry, "NtryDtls"), "TxDtls")
                .Select(tx => Child(tx, "Refs"))
                .Where(r => r is not null);
            foreach (var refElement in refs)
            {
                foreach (var prtry in Children(refElement, "Prtry"))
                {
                    if (string.Equals(Child(prtry, "Tp")?.Value, FiUmsatzIdType, StringComparison.Ordinal))
                    {
                        var reference = Child(prtry, "Ref")?.Value;
                        if (!string.IsNullOrEmpty(reference))
                        {
                            return reference;
                        }
                    }
                }
            }

            var servicingReference = Child(ntry, "AcctSvcrRef")?.Value;
            return string.IsNullOrEmpty(servicingReference) ? null : servicingReference;
        }

        /// <summary>
        /// The counterparty is the other side of the booking direction: a credit (<c>CRDT</c>) lists
        /// the <c>Dbtr</c>, a debit (<c>DBIT</c>) the <c>Cdtr</c>. The name is the first <c>Nm</c>
        /// descendant of the party element which covers both evidenced shapes (<c>Dbtr/Nm</c> and
        /// <c>Dbtr/Pty/Nm</c>); a missing counterparty side falls back to the opposite party's name.
        /// </summary>
        /// <param name="ntry">The <c>Ntry</c> element.</param>
        /// <param name="sign">The amount sign (+1 credit, −1 debit).</param>
        /// <returns>The counterparty name, or <see langword="null"/> when no related party carries a
        /// name.</returns>
        private static string? ExtractCounterparty(XElement ntry, int sign)
        {
            var relatedParties = Children(Child(ntry, "NtryDtls"), "TxDtls")
                .Select(tx => Child(tx, "RltdPties"))
                .FirstOrDefault(p => p is not null);
            if (relatedParties is null)
            {
                return null;
            }

            var primary = Child(relatedParties, sign > 0 ? "Dbtr" : "Cdtr");
            var name = primary?.Descendants().FirstOrDefault(e => e.Name.LocalName == "Nm")?.Value;
            if (!string.IsNullOrEmpty(name))
            {
                return name;
            }

            var fallback = Child(relatedParties, sign > 0 ? "Cdtr" : "Dbtr");
            name = fallback?.Descendants().FirstOrDefault(e => e.Name.LocalName == "Nm")?.Value;
            return string.IsNullOrEmpty(name) ? null : name;
        }

        /// <summary>
        /// An entry name is only acceptable as a flat <c>*.xml</c> file name: the flat-name check
        /// (<see cref="Path.GetFileName(string)"/> must round-trip the full name) rejects directory
        /// entries and every traversal shape (<c>/</c>, <c>\</c>, <c>..</c>, drive letters), and the
        /// extension whitelist banishes nested ZIPs and any non-XML payload.
        /// </summary>
        /// <param name="entryName">The raw <see cref="ZipArchiveEntry.FullName"/>.</param>
        /// <returns><see langword="true"/> when the name is a flat <c>*.xml</c> file name; otherwise
        /// <see langword="false"/>.</returns>
        private static bool IsAllowedEntryName(string entryName)
            => Path.GetFileName(entryName) == entryName
               && entryName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Makes an archive-controlled value (e.g. a <see cref="ZipArchiveEntry"/> name) safe for a
        /// single-line log message by replacing every control character - including carriage return
        /// and line feed - with <c>?</c>, so a crafted entry name cannot forge additional log lines.
        /// </summary>
        /// <param name="value">The raw value to log.</param>
        /// <returns>The sanitized value, safe to interpolate into a log message.</returns>
        internal static string SanitizeForLog(string value)
            => new(value.Select(c => char.IsControl(c) ? '?' : c).ToArray());

        /// <summary>
        /// Copies a decompressed entry stream into a memory stream, aborting as soon as the byte cap
        /// is exceeded (bounded copy as in the backup restore).
        /// </summary>
        /// <param name="source">The decompression stream.</param>
        /// <param name="destination">The destination stream.</param>
        /// <param name="maxBytes">The maximum number of bytes to copy.</param>
        /// <returns><see langword="true"/> when the whole source fit into the cap; otherwise
        /// <see langword="false"/>.</returns>
        private static bool CopyBounded(Stream source, Stream destination, long maxBytes)
        {
            var buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (total > maxBytes)
                {
                    return false;
                }

                destination.Write(buffer, 0, read);
            }

            return true;
        }
    }

    /// <summary>
    /// One extracted archive entry: the flat entry name plus its bounded-extracted content bytes.
    /// </summary>
    /// <param name="Name">The flat <c>*.xml</c> entry name inside the archive.</param>
    /// <param name="Content">The extracted (uncompressed) content bytes.</param>
    /// <returns>The result.</returns>
    internal sealed record CamtArchiveEntry(string Name, byte[] Content);

    /// <summary>
    /// The parsed content of a single <c>Rpt</c> element: its account grouping key plus the booked
    /// entries and the balance-derived period dates.
    /// </summary>
    /// <param name="AccountIdentifier">The grouping key (<c>Acct/Id/IBAN</c>, or <c>Acct/Id/Othr/Id</c>
    /// when no IBAN is present).</param>
    /// <param name="Iban">The account IBAN, or <see langword="null"/> when the account was identified
    /// via the <c>Othr/Id</c> fallback.</param>
    /// <param name="Entries">The booked (<c>BOOK</c>) entries of this report in document order.</param>
    /// <param name="PeriodStart">The earliest <c>Bal/Dt/Dt</c> date, or <see langword="null"/>.</param>
    /// <param name="PeriodEnd">The latest <c>Bal/Dt/Dt</c> date, or <see langword="null"/>.</param>
    /// <returns>The result.</returns>
    internal sealed record CamtReport(
        string AccountIdentifier,
        string? Iban,
        IReadOnlyList<CamtNtry> Entries,
        DateTime? PeriodStart,
        DateTime? PeriodEnd);

    /// <summary>
    /// One booked <c>Ntry</c> of a camt.052 report, already mapped onto the target field semantics.
    /// </summary>
    /// <param name="BookingDate">The booking date (<c>BookgDt/Dt</c>).</param>
    /// <param name="ValutaDate">The value date (<c>ValDt/Dt</c>, falling back to
    /// <see cref="BookingDate"/>).</param>
    /// <param name="Amount">The signed amount (<c>CRDT</c> positive, <c>DBIT</c> negative).</param>
    /// <param name="CurrencyCode">The currency code (<c>Amt/@Ccy</c> with <c>Acct/Ccy</c> fallback), or
    /// <see langword="null"/>.</param>
    /// <param name="Subject">The deterministic subject (<c>FI-UMSATZ-ID</c> reference, else
    /// <c>AcctSvcrRef</c>), or <see langword="null"/>.</param>
    /// <param name="Counterparty">The counterparty name, or <see langword="null"/>.</param>
    /// <param name="PostingDescription">The <c>AddtlNtryInf</c> booking text, or
    /// <see langword="null"/>.</param>
    /// <returns>The result.</returns>
    internal sealed record CamtNtry(
        DateTime BookingDate,
        DateTime ValutaDate,
        decimal Amount,
        string? CurrencyCode,
        string? Subject,
        string? Counterparty,
        string? PostingDescription);
}
