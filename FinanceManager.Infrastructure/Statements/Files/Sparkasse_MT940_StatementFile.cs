using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Statements.Files
{
    /// <summary>
    /// Represents a bank statement file in the Sparkasse MT940 (SWIFT) text export format.
    /// </summary>
    /// <remarks>
    /// Sparkasse online banking can export transactions as <c>.TXT</c> files in the SWIFT MT940 layout:
    /// blocks of <c>:NN:</c>-prefixed tags terminated by a <c>-</c> line. The recognition is generic - it is
    /// driven solely by the tag structure (first non-blank line <c>:20:</c>; <c>:25:</c> and
    /// <c>:60F:</c>/<c>:60M:</c> within the first block, see
    /// <see cref="SparkasseMt940Format.HasMt940Signature"/>) and is not bound to a specific institution,
    /// BIC or bank code. Leading blank lines, a trailing <c>-</c> without a final line break and a decoded
    /// <c>U+FEFF</c> byte order mark remnant on the first line are tolerated; encoding detection (UTF-8,
    /// UTF-16, Windows-1252 and friends) is inherited from <see cref="TextStatementFile"/>.
    /// </remarks>
    public class Sparkasse_MT940_StatementFile : TextStatementFile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Sparkasse_MT940_StatementFile"/> class with the specified logger.
        /// </summary>
        /// <param name="logger">The logger to use for logging diagnostic and operational information.</param>
        public Sparkasse_MT940_StatementFile(ILogger<Sparkasse_MT940_StatementFile> logger) : base(logger)
        {
        }

        /// <summary>
        /// Loads the specified file and verifies the MT940 tag signature: the first non-blank line must be
        /// a <c>:20:</c> tag and the first block must contain a <c>:25:</c> and a <c>:60F:</c> or
        /// <c>:60M:</c> tag.
        /// </summary>
        /// <param name="fileName">The original filename of the statement file (used for logging or metadata). May be null or empty.</param>
        /// <param name="fileBytes">The contents of the file as a byte array. Cannot be null.</param>
        /// <returns>
        /// <see langword="true"/> if the file is a supported text file satisfying the MT940 signature;
        /// otherwise <see langword="false"/>.
        /// </returns>
        public override bool Load(string fileName, byte[] fileBytes)
        {
            if (!base.Load(fileName, fileBytes))
            {
                return false;
            }

            return SparkasseMt940Format.HasMt940Signature(ReadContent());
        }
    }
}
