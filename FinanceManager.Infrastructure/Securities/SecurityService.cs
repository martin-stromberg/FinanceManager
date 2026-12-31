using FinanceManager.Application.Securities;
using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Domain.Attachments;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Securities;

/// <summary>
/// Service for managing securities (CRUD, archiving and attachment handling).
/// </summary>
public sealed class SecurityService : ISecurityService
{
    private readonly AppDbContext _db;
    private readonly IEffectiveSecurityTransactionService _effectiveTransactions;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityService"/> class.
    /// </summary>
    /// <param name="db">The application's <see cref="AppDbContext"/> used to query and persist securities and related entities.</param>
    /// <param name="effectiveTransactions">Canonical reversal-resolved transaction source shared with the analysis chain.</param>
    public SecurityService(AppDbContext db, IEffectiveSecurityTransactionService effectiveTransactions)
    {
        _db = db;
        _effectiveTransactions = effectiveTransactions;
    }

    /// <summary>
    /// Lists securities for the specified owner.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier used to scope the query.</param>
    /// <param name="onlyActive">When <c>true</c> only active securities are returned.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A list of <see cref="SecurityDto"/> for the owner (may be empty).</returns>
    public async Task<IReadOnlyList<SecurityDto>> ListAsync(Guid ownerUserId, bool onlyActive, CancellationToken ct)
    {
        var q = _db.Securities.AsNoTracking().Where(s => s.OwnerUserId == ownerUserId);
        if (onlyActive) { q = q.Where(s => s.IsActive); }

        var entities = await q.OrderBy(s => s.Name).ToListAsync(ct);
        var effectiveBySecurity = await _effectiveTransactions.LoadAsync(ownerUserId, null, ct);
        var categoryIds = entities.Where(e => e.CategoryId.HasValue).Select(e => e.CategoryId!.Value).Distinct().ToList();
        var categoryNames = categoryIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.SecurityCategories.AsNoTracking()
                .Where(c => categoryIds.Contains(c.Id) && c.OwnerUserId == ownerUserId)
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var list = new List<SecurityDto>(entities.Count);
        foreach (var entity in entities)
        {
            var openQuantity = effectiveBySecurity.TryGetValue(entity.Id, out var effective)
                ? SecurityValuationHelper.PositionQuantity(effective.ActiveTransactions)
                : 0m;
            list.Add(await MapToDtoAsync(entity, ownerUserId, ct, openQuantity, categoryNames));
        }

        return list;
    }

    /// <summary>
    /// Gets a single security by id for the specified owner.
    /// </summary>
    /// <param name="id">Identifier of the security.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <see cref="SecurityDto"/> when found; otherwise <c>null</c>.</returns>
    public async Task<SecurityDto?> GetAsync(Guid id, Guid ownerUserId, CancellationToken ct)
    {
        var entity = await _db.Securities.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (entity == null) return null;
        return await MapToDtoAsync(entity, ownerUserId, ct);
    }

    /// <summary>
    /// Creates a new security for the specified owner.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="name">Name of the security. Must be unique per owner.</param>
    /// <param name="identifier">External identifier for the security (e.g. ISIN).</param>
    /// <param name="description">Optional description.</param>
    /// <param name="alphaVantageCode">Optional AlphaVantage code for price lookup.</param>
    /// <param name="currencyCode">Currency code of the security.</param>
    /// <param name="categoryId">Optional category id; when supplied must belong to the owner.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="region">Optional region of the security used for regional distribution.</param>
    /// <param name="sector">Optional sector of the security used for sector distribution.</param>
    /// <returns>The created <see cref="SecurityDto"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when the category is invalid or the security name is not unique for the owner.</exception>
    public async Task<SecurityDto> CreateAsync(Guid ownerUserId, string name, string identifier, string? description, string? alphaVantageCode, string currencyCode, Guid? categoryId, CancellationToken ct, string? region = null, string? sector = null)
    {
        if (categoryId != null)
        {
            bool catExists = await _db.SecurityCategories.AnyAsync(c => c.Id == categoryId && c.OwnerUserId == ownerUserId, ct);
            if (!catExists) { throw new ArgumentException("Invalid category", nameof(categoryId)); }
        }
        bool exists = await _db.Securities.AnyAsync(s => s.OwnerUserId == ownerUserId && s.Name == name, ct);
        if (exists) { throw new ArgumentException("Security name must be unique per user", nameof(name)); }

        var entity = new FinanceManager.Domain.Securities.Security(ownerUserId, name, identifier, description, alphaVantageCode, currencyCode, categoryId, region, sector);
        _db.Securities.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await MapToDtoAsync(entity, ownerUserId, ct);
    }

    /// <summary>
    /// Updates an existing security.
    /// </summary>
    /// <param name="id">Identifier of the security to update.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="name">New name of the security.</param>
    /// <param name="identifier">New identifier.</param>
    /// <param name="description">New description.</param>
    /// <param name="alphaVantageCode">New AlphaVantage code.</param>
    /// <param name="currencyCode">New currency code.</param>
    /// <param name="categoryId">New category id (optional).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="region">Optional region of the security used for regional distribution.</param>
    /// <param name="sector">Optional sector of the security used for sector distribution.</param>
    /// <returns>The updated <see cref="SecurityDto"/>, or <c>null</c> when the security was not found.</returns>
    /// <exception cref="ArgumentException">Thrown when the new name conflicts with another security of the same owner or when the category is invalid.</exception>
    public async Task<SecurityDto?> UpdateAsync(Guid id, Guid ownerUserId, string name, string identifier, string? description, string? alphaVantageCode, string currencyCode, Guid? categoryId, CancellationToken ct, string? region = null, string? sector = null)
    {
        var entity = await _db.Securities.FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (entity == null) { return null; }

        if (!string.Equals(entity.Name, name, StringComparison.OrdinalIgnoreCase))
        {
            var exists = await _db.Securities.AnyAsync(s => s.OwnerUserId == ownerUserId && s.Name == name && s.Id != id, ct);
            if (exists) { throw new ArgumentException("Security name must be unique per user", nameof(name)); }
        }
        if (categoryId != null)
        {
            bool catExists = await _db.SecurityCategories.AnyAsync(c => c.Id == categoryId && c.OwnerUserId == ownerUserId, ct);
            if (!catExists) { throw new ArgumentException("Invalid category", nameof(categoryId)); }
        }

        entity.Update(name, identifier, description, alphaVantageCode, currencyCode, categoryId, region, sector);
        await _db.SaveChangesAsync(ct);

        return await MapToDtoAsync(entity, ownerUserId, ct);
    }

    /// <summary>
    /// Archives (marks as inactive) the specified security.
    /// </summary>
    /// <param name="id">Identifier of the security to archive.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the security was found and archived; otherwise <c>false</c> when not found or already inactive.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the security still holds a quantity (open position) — only empty positions may be archived.</exception>
    public async Task<bool> ArchiveAsync(Guid id, Guid ownerUserId, CancellationToken ct)
    {
        var entity = await _db.Securities.FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (entity == null || !entity.IsActive) { return false; }
        var openQuantity = await ComputeOpenQuantityAsync(id, ownerUserId, ct);
        if (openQuantity != 0m)
        {
            throw new InvalidOperationException(
                $"Cannot archive a security with a non-zero position quantity ({openQuantity} units). Archive is reserved for positions without holdings; negative quantities are booking inconsistencies and must be corrected first.");
        }
        entity.Archive();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Reactivates (unarchives) the specified security.
    /// </summary>
    /// <param name="id">Identifier of the security to reactivate.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the security was found and reactivated; otherwise <c>false</c> when not found or already active.</returns>
    public async Task<bool> UnarchiveAsync(Guid id, Guid ownerUserId, CancellationToken ct)
    {
        var entity = await _db.Securities.FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (entity == null || entity.IsActive) { return false; }
        entity.Unarchive();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Deletes a security if it exists and is archived.
    /// </summary>
    /// <param name="id">Identifier of the security to delete.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the security existed and was removed; otherwise <c>false</c>.</returns>
    public async Task<bool> DeleteAsync(Guid id, Guid ownerUserId, CancellationToken ct)
    {
        var entity = await _db.Securities.FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (entity == null) { return false; }
        if (entity.IsActive) { return false; }

        // Delete attachments for this security
        await _db.Attachments
            .Where(a => a.OwnerUserId == ownerUserId && a.EntityKind == AttachmentEntityKind.Security && a.EntityId == entity.Id)
            .ExecuteDeleteAsync(ct);

        _db.Securities.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Counts securities for the owner, optionally filtering to active securities.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="onlyActive">When <c>true</c> only active securities are counted.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The number of matching securities.</returns>
    public Task<int> CountAsync(Guid ownerUserId, bool onlyActive, CancellationToken ct)
    {
        var q = _db.Securities.AsNoTracking().Where(s => s.OwnerUserId == ownerUserId);
        if (onlyActive) { q = q.Where(s => s.IsActive); }
        return q.CountAsync(ct);
    }

    /// <summary>
    /// Sets or clears a symbol attachment reference for the security.
    /// </summary>
    /// <param name="id">Identifier of the security.</param>
    /// <param name="ownerUserId">Owner user identifier used to validate ownership.</param>
    /// <param name="attachmentId">Attachment identifier to set, or <c>null</c> to clear.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the change has been persisted.</returns>
    /// <exception cref="ArgumentException">Thrown when the security is not found or not owned by the user.</exception>
    public async Task SetSymbolAttachmentAsync(Guid id, Guid ownerUserId, Guid? attachmentId, CancellationToken ct)
    {
        var sec = await _db.Securities.FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == ownerUserId, ct);
        if (sec == null) throw new ArgumentException("Security not found", nameof(id));
        sec.SetSymbolAttachment(attachmentId);
        await _db.SaveChangesAsync(ct);
    }

    // Map a domain Security entity to its DTO representation.
    /// <summary>
    /// Computes the open holding quantity for a security from the canonical reversal-resolved
    /// transaction basis. This is intentionally the same positional basis used by return analysis,
    /// the portfolio report and derived valuations: signed buy quantities minus absolute sell
    /// quantities, with phantom positions displayed as zero and negative inconsistencies preserved.
    /// </summary>
    /// <param name="securityId">Security identifier.</param>
    /// <param name="ownerUserId">Owner user identifier used to scope the effective transaction query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The canonical position quantity; zero when no effective postings exist.</returns>
    private async Task<decimal> ComputeOpenQuantityAsync(Guid securityId, Guid ownerUserId, CancellationToken ct)
    {
        var effectiveBySecurity = await _effectiveTransactions.LoadAsync(ownerUserId, securityId, ct);
        return effectiveBySecurity.TryGetValue(securityId, out var effective)
            ? SecurityValuationHelper.PositionQuantity(effective.ActiveTransactions)
            : 0m;
    }

    private async Task<SecurityDto> MapToDtoAsync(
        FinanceManager.Domain.Securities.Security s,
        Guid ownerUserId,
        CancellationToken ct,
        decimal? openQuantity = null,
        IReadOnlyDictionary<Guid, string>? categoryNames = null)
    {
        string? categoryName = null;
        if (s.CategoryId != null)
        {
            if (categoryNames is not null)
            {
                categoryNames.TryGetValue(s.CategoryId.Value, out categoryName);
            }
            else
            {
                categoryName = await _db.SecurityCategories
                    .Where(c => c.Id == s.CategoryId && c.OwnerUserId == ownerUserId)
                    .Select(c => c.Name)
                    .FirstOrDefaultAsync(ct);
            }
        }

        return new SecurityDto
        {
            Id = s.Id,
            Name = s.Name,
            Description = s.Description,
            Identifier = s.Identifier,
            AlphaVantageCode = s.AlphaVantageCode,
            CurrencyCode = s.CurrencyCode,
            CategoryId = s.CategoryId,
            CategoryName = categoryName,
            IsActive = s.IsActive,
            CreatedUtc = s.CreatedUtc,
            ArchivedUtc = s.ArchivedUtc,
            SymbolAttachmentId = s.SymbolAttachmentId,
            HasPriceError = s.HasPriceError,
            PriceErrorMessage = s.PriceErrorMessage,
            PriceErrorSinceUtc = s.PriceErrorSinceUtc,
            OpenQuantity = openQuantity ?? await ComputeOpenQuantityAsync(s.Id, ownerUserId, ct),
            Region = s.Region,
            Sector = s.Sector
        };
    }
}
