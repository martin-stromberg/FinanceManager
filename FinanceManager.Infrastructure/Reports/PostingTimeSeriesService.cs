using FinanceManager.Application.Reports;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Contacts;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Reports;

/// <summary>
/// Service that provides time series of posting aggregates for reporting purposes.
/// Supports fetching series for a single entity (account/contact/savings plan/security) or aggregated across all entities of a kind.
/// </summary>
public sealed class PostingTimeSeriesService : IPostingTimeSeriesService
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingTimeSeriesService"/> class.
    /// </summary>
    /// <param name="db">The application's <see cref="AppDbContext"/> used to query posting aggregates and ownership information.</param>
    public PostingTimeSeriesService(AppDbContext db) { _db = db; }

    /// <summary>
    /// Helper to clamp the requested number of points to a sensible default and range based on the period.
    /// </summary>
    /// <param name="period">The aggregate period requested.</param>
    /// <param name="take">Requested number of points; when &lt;= 0 a default value based on the period is used.</param>
    /// <returns>A clamped value between 1 and 200.</returns>
    private static int ClampTake(AggregatePeriod period, int take)
        => Math.Clamp(take <= 0 ? (period == AggregatePeriod.Month ? 36 : period == AggregatePeriod.Quarter ? 16 : period == AggregatePeriod.HalfYear ? 12 : 10) : take, 1, 200);

    /// <summary>
    /// Computes the minimum period start date when restricting series by a maximum number of years back.
    /// </summary>
    /// <param name="maxYearsBack">Optional maximum years back to include in the series. When null no minimum is applied.</param>
    /// <returns>The month-aligned minimum <see cref="DateTime"/>, or <c>null</c> when <paramref name="maxYearsBack"/> is null.</returns>
    private static DateTime? ComputeMinDate(int? maxYearsBack)
    {
        if (!maxYearsBack.HasValue) { return null; }
        var v = Math.Clamp(maxYearsBack.Value, 1, 10);
        var today = DateTime.UtcNow.Date;
        return new DateTime(today.Year - v, today.Month, 1); // month aligned
    }

    /// <summary>
    /// Validates that the specified entity is owned by the given user.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier used to validate access to the entity.</param>
    /// <param name="kind">Kind of posting (Bank / Contact / SavingsPlan / Security).</param>
    /// <param name="entityId">Identifier of the entity to check.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the entity exists and is owned by the user; otherwise <c>false</c>.</returns>
    private async Task<bool> IsOwnedAsync(Guid ownerUserId, PostingKind kind, Guid entityId, CancellationToken ct)
        => kind switch
        {
            PostingKind.Bank => await _db.Accounts.AsNoTracking().AnyAsync(a => a.Id == entityId && a.OwnerUserId == ownerUserId, ct),
            PostingKind.Contact => await _db.Contacts.AsNoTracking().AnyAsync(c => c.Id == entityId && c.OwnerUserId == ownerUserId, ct),
            PostingKind.SavingsPlan => await _db.SavingsPlans.AsNoTracking().AnyAsync(p => p.Id == entityId && p.OwnerUserId == ownerUserId, ct),
            PostingKind.Security => await _db.Securities.AsNoTracking().AnyAsync(s => s.Id == entityId && s.OwnerUserId == ownerUserId, ct),
            _ => false
        };

    /// <summary>
    /// Applies the entity reference filter matching the specified posting kind to a postings query.
    /// </summary>
    /// <param name="query">Base postings query.</param>
    /// <param name="kind">Kind of posting (Bank / Contact / SavingsPlan / Security).</param>
    /// <param name="entityId">Identifier of the entity to filter by.</param>
    /// <returns>The filtered query.</returns>
    private static IQueryable<Posting> ApplyEntityFilter(IQueryable<Posting> query, PostingKind kind, Guid entityId)
        => kind switch
        {
            PostingKind.Bank => query.Where(p => p.AccountId == entityId),
            PostingKind.Contact => query.Where(p => p.ContactId == entityId),
            PostingKind.SavingsPlan => query.Where(p => p.SavingsPlanId == entityId),
            PostingKind.Security => query.Where(p => p.SecurityId == entityId),
            _ => query.Where(_ => false)
        };

    /// <summary>
    /// Gets a time series of aggregate points for a single entity (account/contact/savings plan/security).
    /// The service validates ownership and returns <c>null</c> when the entity is not owned by the specified user.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier used to validate access to the requested entity.</param>
    /// <param name="kind">Kind of posting (Bank / Contact / SavingsPlan / Security).</param>
    /// <param name="entityId">Identifier of the entity for which to return the series.</param>
    /// <param name="period">Aggregate period (Month/Quarter/HalfYear/Year) to use for the series.</param>
    /// <param name="take">Number of points to return; when &lt;= 0 a period-specific default is used. The value is clamped to [1,200].</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include; when provided the series will be truncated to start no earlier than this many years ago.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// An ordered list of <see cref="AggregatePointDto"/> instances (ascending by period start) or <c>null</c> when the specified entity is not owned by the user.
    /// </returns>
    public async Task<IReadOnlyList<AggregatePointDto>?> GetAsync(
        Guid ownerUserId,
        PostingKind kind,
        Guid entityId,
        AggregatePeriod period,
        int take,
        int? maxYearsBack,
        CancellationToken ct)
    {
        // Validate ownership depending on kind
        if (!await IsOwnedAsync(ownerUserId, kind, entityId, ct)) { return null; }

        take = ClampTake(period, take);
        var minDate = ComputeMinDate(maxYearsBack);

        var q = _db.PostingAggregates.AsNoTracking().Where(pa => pa.Kind == kind && pa.Period == period);
        if (minDate.HasValue)
        {
            q = q.Where(a => a.PeriodStart >= minDate.Value);
        }
        q = kind switch
        {
            PostingKind.Bank => q.Where(a => a.AccountId == entityId),
            PostingKind.Contact => q.Where(a => a.ContactId == entityId),
            PostingKind.SavingsPlan => q.Where(a => a.SavingsPlanId == entityId),
            PostingKind.Security => q.Where(a => a.SecurityId == entityId),
            _ => q.Where(_ => false)
        };

        var latest = await q.OrderByDescending(a => a.PeriodStart).Take(take).ToListAsync(ct);
        return latest.OrderBy(a => a.PeriodStart).Select(a => new AggregatePointDto(a.PeriodStart, a.Amount)).ToList();
    }

    /// <summary>
    /// Gets an aggregated time series across all entities of the given kind that are owned by the user.
    /// The method groups aggregated rows by period start and sums amounts across entities.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier to scope which entities are considered.</param>
    /// <param name="kind">Kind of postings to aggregate across.</param>
    /// <param name="period">Aggregate period to use for the series.</param>
    /// <param name="take">Number of points to return; when &lt;= 0 a period-specific default is used. The value is clamped to [1,200].</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include; when provided the series will be truncated to start no earlier than this many years ago.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An ordered list of <see cref="AggregatePointDto"/> representing the summed series across all owned entities of the requested kind.</returns>
    public async Task<IReadOnlyList<AggregatePointDto>> GetAllAsync(
        Guid ownerUserId,
        PostingKind kind,
        AggregatePeriod period,
        int take,
        int? maxYearsBack,
        CancellationToken ct)
    {
        take = ClampTake(period, take);
        var minDate = ComputeMinDate(maxYearsBack);

        // Filter aggregates for owned entities of the given kind
        var aggregates = _db.PostingAggregates.AsNoTracking().Where(a => a.Kind == kind && a.Period == period);
        if (minDate.HasValue)
        {
            aggregates = aggregates.Where(a => a.PeriodStart >= minDate.Value);
        }
        aggregates = kind switch
        {
            PostingKind.Bank => aggregates.Where(a => _db.Accounts.AsNoTracking().Any(ac => ac.Id == a.AccountId && ac.OwnerUserId == ownerUserId)),
            PostingKind.Contact => aggregates.Where(a => _db.Contacts.AsNoTracking().Any(c => c.Id == a.ContactId && c.OwnerUserId == ownerUserId)),
            PostingKind.SavingsPlan => aggregates.Where(a => _db.SavingsPlans.AsNoTracking().Any(s => s.Id == a.SavingsPlanId && s.OwnerUserId == ownerUserId)),
            PostingKind.Security => aggregates.Where(a => _db.Securities.AsNoTracking().Any(s => s.Id == a.SecurityId && s.OwnerUserId == ownerUserId)),
            _ => aggregates.Where(_ => false)
        };

        // Aggregate sums across all entities per period
        var latestDesc = await aggregates
            .GroupBy(a => a.PeriodStart)
            .Select(g => new { PeriodStart = g.Key, Amount = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.PeriodStart)
            .Take(take)
            .ToListAsync(ct);

        return latestDesc
            .OrderBy(x => x.PeriodStart)
            .Select(x => new AggregatePointDto(x.PeriodStart, x.Amount))
            .ToList();
    }

    /// <summary>
    /// Returns a monthly income/expense split series of a single entity, computed directly from the
    /// postings (grouped by the UTC month of <c>BookingDate</c>, split by amount sign), plus the
    /// current/previous UTC calendar month sums and the year-to-date sums of the current calendar year.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier used to validate access to the requested entity.</param>
    /// <param name="kind">Kind of posting (Bank / Contact / SavingsPlan / Security).</param>
    /// <param name="entityId">Identifier of the entity for which to return the split series.</param>
    /// <param name="take">Number of months to return; when &lt;= 0 a default of 36 is used. The value is clamped to [1,200].</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include in the series.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <see cref="AggregateSplitSeriesDto"/> or <c>null</c> when the specified entity is not owned by the user.</returns>
    public async Task<AggregateSplitSeriesDto?> GetMonthlySplitAsync(
        Guid ownerUserId,
        PostingKind kind,
        Guid entityId,
        int take,
        int? maxYearsBack,
        CancellationToken ct)
    {
        if (!await IsOwnedAsync(ownerUserId, kind, entityId, ct)) { return null; }

        take = ClampTake(AggregatePeriod.Month, take);
        var minDate = ComputeMinDate(maxYearsBack);

        var baseQuery = ApplyEntityFilter(_db.Postings.AsNoTracking().Where(p => p.Kind == kind), kind, entityId);

        var seriesQuery = baseQuery;
        if (minDate.HasValue)
        {
            seriesQuery = seriesQuery.Where(p => p.BookingDate >= minDate.Value);
        }

        // Value-neutral postings (grouped postings attributed to the Self contact, e.g. internal
        // transfers) stay inside the income/expense sums but are additionally exposed per point so
        // consumers can derive value-effective totals.
        var selfContactId = await _db.Contacts.AsNoTracking()
            .Where(c => c.OwnerUserId == ownerUserId && c.Type == ContactType.Self)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(ct);

        var latestDesc = await GroupByMonth(seriesQuery, selfContactId)
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .Take(take)
            .ToListAsync(ct);

        var points = latestDesc
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .Select(x => new AggregateSplitPointDto(new DateTime(x.Year, x.Month, 1, 0, 0, 0, DateTimeKind.Utc), x.Income, x.Expense, x.NeutralIncome, x.NeutralExpense))
            .ToList();

        // Current / previous UTC calendar month sums and year-to-date sums of the current calendar year.
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevMonthStart = monthStart.AddMonths(-1);
        var yearStart = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var summaryMin = prevMonthStart < yearStart ? prevMonthStart : yearStart;

        // Bound the window at 'now': future-dated postings must not inflate the
        // current-month / year-to-date comparisons.
        var summaryGroups = await GroupByMonth(
                baseQuery.Where(p => p.BookingDate >= summaryMin && p.BookingDate <= now),
                selfContactId)
            .ToListAsync(ct);

        var currentMonth = summaryGroups.Where(x => x.Year == monthStart.Year && x.Month == monthStart.Month).ToList();
        var previousMonth = summaryGroups.Where(x => x.Year == prevMonthStart.Year && x.Month == prevMonthStart.Month).ToList();
        var yearToDate = summaryGroups.Where(x => x.Year == yearStart.Year).ToList();

        return new AggregateSplitSeriesDto(
            Points: points,
            CurrentMonthIncome: currentMonth.Sum(x => x.Income),
            CurrentMonthExpense: currentMonth.Sum(x => x.Expense),
            PreviousMonthIncome: previousMonth.Count == 0 ? null : previousMonth.Sum(x => x.Income),
            PreviousMonthExpense: previousMonth.Count == 0 ? null : previousMonth.Sum(x => x.Expense),
            YearToDateIncome: yearToDate.Sum(x => x.Income),
            YearToDateExpense: yearToDate.Sum(x => x.Expense),
            Year: now.Year);
    }

    /// <summary>
    /// Groups postings by the UTC month of <see cref="Posting.BookingDate"/>, summing positive
    /// amounts into <see cref="MonthlySplitRow.Income"/> and negative amounts into
    /// <see cref="MonthlySplitRow.Expense"/>. Shared by the monthly series and the
    /// month/year-to-date summary so both stay consistent.
    /// </summary>
    /// <param name="query">Filtered postings query.</param>
    /// <param name="selfContactId">Identifier of the owner's Self contact used to mark value-neutral
    /// postings (grouped postings attributed to it), or <c>null</c> when none exists.</param>
    /// <returns>An <see cref="IQueryable{T}"/> still translatable by the EF provider.</returns>
    private static IQueryable<MonthlySplitRow> GroupByMonth(IQueryable<Posting> query, Guid? selfContactId)
        => query
            .GroupBy(p => new { p.BookingDate.Year, p.BookingDate.Month })
            .Select(g => new MonthlySplitRow
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Income = g.Sum(x => x.Amount > 0 ? x.Amount : 0m),
                Expense = g.Sum(x => x.Amount < 0 ? x.Amount : 0m),
                NeutralIncome = g.Sum(x => x.Amount > 0 && x.GroupId != Guid.Empty && x.ContactId == selfContactId ? x.Amount : 0m),
                NeutralExpense = g.Sum(x => x.Amount < 0 && x.GroupId != Guid.Empty && x.ContactId == selfContactId ? x.Amount : 0m)
            });

    /// <summary>One month of income/expense sums produced by <see cref="GroupByMonth"/>.</summary>
    private sealed class MonthlySplitRow
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal NeutralIncome { get; set; }
        public decimal NeutralExpense { get; set; }
    }
}
