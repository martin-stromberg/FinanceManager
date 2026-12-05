using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Represents a bank statement file in a Sparkasse transaction CSV export format.
    /// </summary>
    /// <remarks>
    /// Sparkasse online banking can export transactions as fully quoted, <c>;</c>-separated CSV files in
    /// three known header variants ("CSV", "camt.052 als CSV" and "MT940 als CSV"). The recognition is
    /// generic - it is driven solely by the quoted header structure shared by all variants (see
    /// <see cref="SparkasseCsvFormat.RequiredHeaderNames"/>) and is not bound to a specific Sparkasse
    /// institution. Encoding detection (UTF-8, UTF-16, Windows-1252 and friends) is inherited from
    /// <see cref="TextStatementFile"/>; a byte order mark that decoding leaves as <c>U+FEFF</c> at the
    /// start of the first line is tolerated by the signature check.
    /// </remarks>
    public class Sparkasse_Csv_StatementFile : TextStatementFile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_Csv_StatementFile"/> class with the specified logger.
        /// </summary>
        /// <param name="logger">The logger to use for logging diagnostic and operational information.</param>
        public Sparkasse_Csv_StatementFile(ILogger<Sparkasse_Csv_StatementFile> logger) : base(logger)
        {
        }

        /// <summary>
        /// Loads the specified file and verifies that its first non-empty line is a fully quoted CSV header
        /// containing all required Sparkasse column names.
        /// </summary>
        /// <param name="fileName">The original filename of the statement file (used for logging or metadata). May be null or empty.</param>
        /// <param name="fileBytes">The contents of the file as a byte array. Cannot be null.</param>
        /// <returns>
        /// <see langword="true"/> if the file is a supported text file whose first non-empty line satisfies
        /// the Sparkasse CSV header signature; otherwise <see langword="false"/>.
        /// </returns>
        public override bool Load(string fileName, byte[] fileBytes)
        {
            if (!base.Load(fileName, fileBytes))
            {
                return false;
            }

            var headerLine = ReadContent().FirstOrDefault(line => !SparkasseCsvFormat.IsBlankLine(line));
            return headerLine is not null && SparkasseCsvFormat.TryGetHeaderIndexMap(headerLine, out _);
        }
    }
}
