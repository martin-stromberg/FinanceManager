using FinanceManager.Domain.Postings; // AggregatePeriod

namespace FinanceManager.Application.Reports;

/// <summary>
/// Provides aggregated posting time series (already pre-aggregated in PostingAggregates) for different posting kinds / entities.
/// </summary>
public interface IPostingTimeSeriesService
{
    /// <summary>
    /// Returns an ordered (ascending by PeriodStart) list of aggregate points or null when the entity does not belong to the user.
    /// Optional maxYearsBack (1..10) limits the earliest PeriodStart considered.
    /// </summary>
    /// <param name="ownerUserId">The owner user id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="entityId">The entity id.</param>
    /// <param name="period">The period.</param>
    /// <param name="take">The take.</param>
    /// <param name="maxYearsBack">The max years back.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AggregatePointDto>?> GetAsync(
        Guid ownerUserId,
        PostingKind kind,
        Guid entityId,
        AggregatePeriod period,
        int take,
        int? maxYearsBack,
        CancellationToken ct);

    /// <summary>
    /// Returns an ordered (ascending) list of aggregate points across ALL owned entities of the given posting kind.
    /// If the user owns no entities of that kind, an empty list is returned.
    /// Optional maxYearsBack (1..10) limits the earliest PeriodStart considered.
    /// </summary>
    /// <param name="ownerUserId">The owner user id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="period">The period.</param>
    /// <param name="take">The take.</param>
    /// <param name="maxYearsBack">The max years back.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AggregatePointDto>> GetAllAsync(
        Guid ownerUserId,
        PostingKind kind,
        AggregatePeriod period,
        int take,
        int? maxYearsBack,
        CancellationToken ct);

    /// <summary>
    /// Returns a monthly income/expense split series of a single entity, computed directly from the
    /// postings (grouped by the UTC month of <c>BookingDate</c>, split by amount sign), plus the
    /// current/previous UTC calendar month sums and the year-to-date sums of the current calendar year.
    /// Returns <c>null</c> when the entity is not owned by the specified user.
    /// </summary>
    /// <param name="ownerUserId">The owner user id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="entityId">The entity id.</param>
    /// <param name="take">Number of months to return; when &lt;= 0 a default of 36 is used. The value is clamped to [1,200].</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include in the series.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <see cref="AggregateSplitSeriesDto"/> or <c>null</c> when the entity is not owned by the user.</returns>
    Task<AggregateSplitSeriesDto?> GetMonthlySplitAsync(
        Guid ownerUserId,
        PostingKind kind,
        Guid entityId,
        int take,
        int? maxYearsBack,
        CancellationToken ct);
}
