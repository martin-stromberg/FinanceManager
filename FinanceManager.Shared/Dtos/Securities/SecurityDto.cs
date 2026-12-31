using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Attributes;

namespace FinanceManager.Shared.Dtos.Securities;

/// <summary>
/// DTO describing a security (stock or fund) including categorization and status metadata.
/// </summary>
[EntityKind(PostingKind.Security)]
public sealed class SecurityDto
{
    /// <summary>Unique security identifier.</summary>
    public Guid Id { get; set; }
    /// <summary>Display name of the security.</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>Optional description.</summary>
    public string? Description { get; set; }
    /// <summary>Primary identifier (e.g., ISIN, ticker).</summary>
    public string Identifier { get; set; } = string.Empty;
    /// <summary>Optional AlphaVantage code for price lookups.</summary>
    public string? AlphaVantageCode { get; set; }
    /// <summary>Currency code (ISO 4217).</summary>
    public string CurrencyCode { get; set; } = "EUR";
    /// <summary>Optional category id.</summary>
    public Guid? CategoryId { get; set; }
    /// <summary>Optional category name for display.</summary>
    public string? CategoryName { get; set; }
    /// <summary>Indicates whether the security is currently active.</summary>
    public bool IsActive { get; set; }
    /// <summary>UTC timestamp when the security was created.</summary>
    public DateTime CreatedUtc { get; set; }
    /// <summary>UTC timestamp when the security was archived, if any.</summary>
    public DateTime? ArchivedUtc { get; set; }
    /// <summary>Optional symbol attachment id.</summary>
    public Guid? SymbolAttachmentId { get; set; }
    /// <summary>
    /// A value indicating whether a pricing error has occurred for the current instance.
    /// </summary>
    public bool HasPriceError { get; set; }
    /// <summary>Normalized provider error message recorded for the last failed price fetch, if any.</summary>
    public string? PriceErrorMessage { get; set; }
    /// <summary>UTC timestamp when the last price fetch failed, if any.</summary>
    public DateTime? PriceErrorSinceUtc { get; set; }
    /// <summary>
    /// Current position quantity from the canonical reversal-resolved transaction basis. Complete
    /// reversal pairs are eliminated, inconsistent reversal postings remain effective, sell quantities
    /// reduce the position by their absolute value and negative quantities are never clamped. A
    /// phantom position (positive open FIFO lots but non-positive net quantity) is reported as zero.
    /// Null when not computed.
    /// </summary>
    public decimal? OpenQuantity { get; set; }
    /// <summary>Optional region of the security (e.g. "Europa", "Nordamerika") used for regional distribution.</summary>
    public string? Region { get; set; }
    /// <summary>Optional sector of the security (e.g. "Technologie", "Pharma") used for sector distribution.</summary>
    public string? Sector { get; set; }
}
