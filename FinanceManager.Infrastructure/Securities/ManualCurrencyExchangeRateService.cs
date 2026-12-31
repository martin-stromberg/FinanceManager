using FinanceManager.Application.Securities;
using FinanceManager.Domain.Securities;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Securities;

/// <summary>
/// Entity Framework backed implementation of <see cref="IManualCurrencyExchangeRateService"/>.
/// Every query is scoped to the owner passed by the caller; manual rates never enter the global
/// <see cref="CurrencyExchangeRate"/> reference pool.
/// </summary>
public sealed class ManualCurrencyExchangeRateService : IManualCurrencyExchangeRateService
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="ManualCurrencyExchangeRateService"/> class.
    /// </summary>
    /// <param name="db">Application database context.</param>
    public ManualCurrencyExchangeRateService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ManualCurrencyExchangeRateDto>> ListAsync(Guid ownerUserId, CancellationToken ct)
    {
        return await _db.ManualCurrencyExchangeRates
            .AsNoTracking()
            .Where(r => r.OwnerUserId == ownerUserId)
            .OrderBy(r => r.CurrencyCode)
            .ThenBy(r => r.Date)
            .Select(r => new ManualCurrencyExchangeRateDto(r.Id, r.CurrencyCode, r.Date, r.RatePerEur, r.CreatedUtc, r.ModifiedUtc))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ManualCurrencyExchangeRateDto> UpsertAsync(Guid ownerUserId, ManualCurrencyExchangeRateRequest request, CancellationToken ct)
    {
        if (request == null) { throw new ArgumentNullException(nameof(request)); }
        var currency = ValidateAndNormalize(request);

        var existing = await _db.ManualCurrencyExchangeRates
            .FirstOrDefaultAsync(r => r.OwnerUserId == ownerUserId && r.CurrencyCode == currency && r.Date == request.Date.Date, ct);

        if (existing == null)
        {
            existing = new ManualCurrencyExchangeRate(ownerUserId, currency, request.Date, request.RatePerEur);
            _db.ManualCurrencyExchangeRates.Add(existing);
        }
        else
        {
            existing.UpdateRate(request.RatePerEur);
        }

        await _db.SaveChangesAsync(ct);
        return new ManualCurrencyExchangeRateDto(existing.Id, existing.CurrencyCode, existing.Date, existing.RatePerEur, existing.CreatedUtc, existing.ModifiedUtc);
    }

    private static string ValidateAndNormalize(ManualCurrencyExchangeRateRequest request)
    {
        var currency = (request.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        if (currency.Length != 3 || currency.Any(c => c is < 'A' or > 'Z'))
        {
            throw new ArgumentException("Currency code must consist of exactly three ASCII letters.", nameof(request));
        }

        if (currency == "EUR")
        {
            throw new ArgumentException("Manual EUR rates are not allowed because the EUR conversion factor is fixed at 1.", nameof(request));
        }

        if (request.Date.Date > DateTime.Today)
        {
            throw new ArgumentException("Manual exchange rates cannot be entered for future dates.", nameof(request));
        }

        if (request.RatePerEur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Rate must be positive.");
        }

        return currency;
    }
}
