using FinanceManager.Application.Securities.ReturnAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Securities.ReturnAnalysis;

/// <summary>
/// EF Core implementation of <see cref="IEffectiveSecurityTransactionService"/>. Loads security
/// postings for the owner (joined through <c>Securities</c> to enforce ownership) and resolves the
/// effective transaction basis per security via <see cref="SecurityReversalResolver"/>.
/// </summary>
public sealed class EffectiveSecurityTransactionService : IEffectiveSecurityTransactionService
{
    private readonly AppDbContext _db;
    private readonly ILogger<EffectiveSecurityTransactionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EffectiveSecurityTransactionService"/> class.
    /// </summary>
    /// <param name="db">Application database context.</param>
    /// <param name="logger">Logger used to warn about remaining reversal inconsistencies.</param>
    public EffectiveSecurityTransactionService(AppDbContext db, ILogger<EffectiveSecurityTransactionService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyDictionary<Guid, EffectiveSecurityTransactions>> LoadAsync(
        Guid ownerUserId, Guid? securityId, CancellationToken ct)
    {
        var query = _db.Postings
            .AsNoTracking()
            .Join(
                _db.Securities,
                p => p.SecurityId,
                s => (Guid?)s.Id,
                (p, s) => new { p, s })
            .Where(x => x.s.OwnerUserId == ownerUserId && x.p.SecuritySubType != null);

        if (securityId.HasValue)
        {
            query = query.Where(x => x.p.SecurityId == securityId.Value);
        }

        var rows = await query
            .Select(x => new
            {
                SecurityId = x.p.SecurityId!.Value,
                x.p.Id,
                x.p.BookingDate,
                Type = x.p.SecuritySubType!.Value,
                x.p.Amount,
                x.p.Quantity,
                x.p.GroupId,
                x.p.ReversedByPostingId,
                x.p.ReversalForPostingId,
                x.p.IsPreliminary
            })
            .ToListAsync(ct);

        var result = new Dictionary<Guid, EffectiveSecurityTransactions>();

        foreach (var group in rows.GroupBy(r => r.SecurityId))
        {
            var snapshots = group
                .Select(r => new SecurityPostingSnapshot(
                    r.Id, r.BookingDate, r.Type, r.Amount, r.Quantity, r.GroupId,
                    r.ReversedByPostingId, r.ReversalForPostingId, r.IsPreliminary))
                .ToList();

            var resolved = SecurityReversalResolver.Resolve(snapshots);
            result[group.Key] = resolved;

            if (resolved.Inconsistencies.Count > 0)
            {
                _logger.LogWarning(
                    "EffectiveSecurityTransactionService: security {SecurityId} has {Count} reversal inconsistencies in the effective calculation basis.",
                    group.Key, resolved.Inconsistencies.Count);
            }
        }

        return result;
    }
}
