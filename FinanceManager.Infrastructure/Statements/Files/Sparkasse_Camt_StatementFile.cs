using Microsoft.Extensions.Logging;
using System.Text;

namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Represents a bank statement file in the Sparkasse camt.052 archive format: a ZIP container
    /// carrying one ISO 20022 <c>BkToCstmrAcctRpt</c> XML document per booking day
    /// (<c>JJJJ.MM.TT.xml</c>), evidenced in the namespaces <c>camt.052.001.02</c> and
    /// <c>camt.052.001.08</c>.
    /// </summary>
    /// <remarks>
    /// The recognition is generic - the ZIP signature (<c>PK</c>) plus the archive limits of
    /// <see cref="SparkasseCamtFormat"/> and at least one entry satisfying the camt document signature
    /// (<c>Document</c> root in a <c>camt.052.001.*</c> namespace with a <c>BkToCstmrAcctRpt</c>
    /// child) - and is not bound to a specific institution, BIC or bank code. The type derives from
    /// <see cref="BaseStatementFile"/> following the binary pattern of <see cref="PdfStatementFile"/>:
    /// <see cref="TextStatementFile"/> cannot be reused because its NUL-byte heuristic rejects every
    /// ZIP container (<c>PK\x03\x04</c> always embeds a zero byte). Limit violations and malformed
    /// archives surface as <see cref="Load"/> returning <see langword="false"/> - the "not recognized"
    /// convention of the statement pipeline, never as exceptions.
    /// </remarks>
    public class Sparkasse_Camt_StatementFile : BaseStatementFile
    {
        private IReadOnlyList<CamtArchiveEntry> _xmlEntries = Array.Empty<CamtArchiveEntry>();

        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_Camt_StatementFile"/> class with the
        /// specified logger.
        /// </summary>
        /// <param name="logger">The logger to use for logging diagnostic and operational information.</param>
        public Sparkasse_Camt_StatementFile(ILogger<Sparkasse_Camt_StatementFile> logger) : base(logger)
        {
        }

        /// <summary>
        /// Gets the archive entries extracted by the last successful <see cref="Load"/> call. This is
        /// the typed data channel consumed by the camt statement parser: the raw bytes let
        /// <see cref="System.Xml.XmlReader"/> honor the BOM and the <c>encoding</c> declaration of each
        /// document - a string channel would break that contract. The collection is reset on every
        /// <see cref="Load"/> call (the method is re-entrant) and is empty before the first successful
        /// load.
        /// </summary>
        internal IReadOnlyList<CamtArchiveEntry> XmlEntries => _xmlEntries;

        /// <summary>
        /// Loads the specified file and verifies the camt.052 archive signature: a ZIP container within
        /// all safety limits whose entries are flat <c>*.xml</c> names, of which at least one satisfies
        /// <see cref="SparkasseCamtFormat.IsCamtDocument(byte[])"/>.
        /// </summary>
        /// <param name="fileName">The original filename of the statement file (used for logging or metadata). May be null or empty.</param>
        /// <param name="fileBytes">The contents of the file as a byte array. Cannot be null.</param>
        /// <returns>
        /// <see langword="true"/> if the file is a camt.052 archive passing all safety limits;
        /// otherwise <see langword="false"/> (non-ZIP bytes, empty/broken archives, foreign content,
        /// missing camt signature or any limit violation).
        /// </returns>
        public override bool Load(string fileName, byte[] fileBytes)
        {
            // The null/empty gate must run before base.Load - the base implementation throws
            // ArgumentNullException on a null byte array, while the statement convention demands a
            // plain "not recognized".
            _xmlEntries = Array.Empty<CamtArchiveEntry>();
            if (fileBytes is null || fileBytes.Length == 0)
            {
                return false;
            }

            if (!SparkasseCamtFormat.HasZipSignature(fileBytes))
            {
                return false;
            }

            if (!base.Load(fileName, fileBytes))
            {
                return false;
            }

            if (!SparkasseCamtFormat.TryExtractEntries(fileBytes, out var entries) || entries is null)
            {
                return false;
            }

            if (!entries.Any(entry => SparkasseCamtFormat.IsCamtDocument(entry.Content)))
            {
                Logger?.LogDebug("Archive {FileName} contains no camt.052 document; not claimed", fileName ?? "<null>");
                return false;
            }

            _xmlEntries = entries;
            Logger?.LogInformation("Recognized camt.052 archive {FileName} with {EntryCount} XML entries", fileName ?? "<null>", entries.Count);
            return true;
        }

        /// <summary>
        /// Returns the XML document text of each extracted archive entry (UTF-8 decoded, in entry
        /// order).
        /// </summary>
        /// <remarks>
        /// One string per archive entry - deliberately not concatenated (that would produce an invalid
        /// multi-root "document" and lose the entry boundaries) and not empty (the XML texts <em>are</em>
        /// the textual content of the archive). The camt parser does <b>not</b> consume this channel -
        /// it reads <see cref="XmlEntries"/> - but <see cref="ReadContent"/> is invoked by the
        /// type-agnostic backup JSON parser on every loaded file type, so the implementation must
        /// never throw: it only decodes bytes that were already validated and bounded by
        /// <see cref="Load"/>.
        /// </remarks>
        /// <returns>An enumerable collection with one XML document string per archive entry. The
        /// collection is empty before the first successful <see cref="Load"/>.</returns>
        public override IEnumerable<string> ReadContent()
            => _xmlEntries.Select(entry => Encoding.UTF8.GetString(entry.Content));
    }
}
