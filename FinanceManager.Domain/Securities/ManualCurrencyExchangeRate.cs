namespace FinanceManager.Domain.Securities;

/// <summary>
/// Represents a user-owned manually entered foreign-exchange rate using the same convention as
/// <see cref="CurrencyExchangeRate"/>: how many units of <see cref="CurrencyCode"/> one EUR buys on
/// <see cref="Date"/>. Manual rates are deliberately separate from the global reference-rate pool so a
/// user's input never changes objective shared reference data for other users.
/// </summary>
public sealed class ManualCurrencyExchangeRate : Entity
{
    /// <summary>
    /// Parameterless constructor for ORM/deserialization.
    /// </summary>
    private ManualCurrencyExchangeRate() { }

    /// <summary>
    /// Creates a new user-owned manual exchange rate.
    /// </summary>
    /// <param name="ownerUserId">Identifier of the user who owns the manual rate.</param>
    /// <param name="currencyCode">ISO-4217 currency code of the foreign currency; normalized to uppercase.</param>
    /// <param name="date">Date the rate applies to. The time component is ignored.</param>
    /// <param name="ratePerEur">Units of <paramref name="currencyCode"/> per 1 EUR. Must be positive.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="currencyCode"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="ratePerEur"/> is not positive.</exception>
    public ManualCurrencyExchangeRate(Guid ownerUserId, string currencyCode, DateTime date, decimal ratePerEur)
    {
        OwnerUserId = Guards.NotEmpty(ownerUserId, nameof(ownerUserId));
        CurrencyCode = Guards.NotNullOrWhiteSpace(currencyCode, nameof(currencyCode)).Trim().ToUpperInvariant();
        Date = date.Date;
        RatePerEur = ratePerEur > 0m ? ratePerEur : throw new ArgumentOutOfRangeException(nameof(ratePerEur), "Rate must be positive.");
    }

    /// <summary>
    /// Gets the identifier of the user who owns this manual rate.
    /// </summary>
    /// <value>The owner user identifier.</value>
    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// Gets the ISO-4217 code of the foreign currency (uppercase).
    /// </summary>
    /// <value>The normalized currency code.</value>
    public string CurrencyCode { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the date the rate applies to (date component only).
    /// </summary>
    /// <value>The rate date.</value>
    public DateTime Date { get; private set; }

    /// <summary>
    /// Gets how many units of <see cref="CurrencyCode"/> one EUR buys on <see cref="Date"/>.
    /// </summary>
    /// <value>Foreign currency units per 1 EUR.</value>
    public decimal RatePerEur { get; private set; }

    /// <summary>
    /// Updates the manually entered rate value and marks the entity as modified.
    /// </summary>
    /// <param name="ratePerEur">New positive rate in foreign currency units per 1 EUR.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="ratePerEur"/> is not positive.</exception>
    public void UpdateRate(decimal ratePerEur)
    {
        RatePerEur = ratePerEur > 0m ? ratePerEur : throw new ArgumentOutOfRangeException(nameof(ratePerEur), "Rate must be positive.");
        Touch();
    }

    /// <summary>
    /// DTO carrying the serializable state of a <see cref="ManualCurrencyExchangeRate"/> for backup purposes.
    /// </summary>
    /// <param name="Id">Identifier of the manual exchange-rate record.</param>
    /// <param name="OwnerUserId">Identifier of the user who owned the record in the backup.</param>
    /// <param name="CurrencyCode">ISO-4217 code of the foreign currency (uppercase).</param>
    /// <param name="Date">Date the rate applies to (date component only).</param>
    /// <param name="RatePerEur">Foreign currency units per 1 EUR.</param>
    /// <param name="CreatedUtc">UTC timestamp when the record was created.</param>
    /// <param name="ModifiedUtc">UTC timestamp when the record was last modified, or <c>null</c>.</param>
    /// <returns>The result.</returns>
    public sealed record ManualCurrencyExchangeRateBackupDto(
        Guid Id,
        Guid OwnerUserId,
        string CurrencyCode,
        DateTime Date,
        decimal RatePerEur,
        DateTime CreatedUtc,
        DateTime? ModifiedUtc = null);

    /// <summary>
    /// Creates a backup DTO for this manual exchange-rate record.
    /// </summary>
    /// <returns>A <see cref="ManualCurrencyExchangeRateBackupDto"/> containing the serializable state of this record.</returns>
    public ManualCurrencyExchangeRateBackupDto ToBackupDto()
        => new(Id, OwnerUserId, CurrencyCode, Date, RatePerEur, CreatedUtc, ModifiedUtc);

    /// <summary>
    /// Assigns values from a backup DTO to this entity.
    /// </summary>
    /// <param name="dto">Backup DTO to read values from.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dto"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the backup rate is not positive.</exception>
    public void AssignBackupDto(ManualCurrencyExchangeRateBackupDto dto)
    {
        if (dto == null) { throw new ArgumentNullException(nameof(dto)); }
        Id = dto.Id != Guid.Empty ? dto.Id : Guid.NewGuid();
        OwnerUserId = Guards.NotEmpty(dto.OwnerUserId, nameof(dto.OwnerUserId));
        CurrencyCode = Guards.NotNullOrWhiteSpace(dto.CurrencyCode, nameof(dto.CurrencyCode)).Trim().ToUpperInvariant();
        Date = dto.Date.Date;
        RatePerEur = dto.RatePerEur > 0m ? dto.RatePerEur : throw new ArgumentOutOfRangeException(nameof(dto.RatePerEur), "Rate must be positive.");
        SetDates(dto.CreatedUtc, dto.ModifiedUtc);
    }
}
