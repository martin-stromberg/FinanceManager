using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// One row of the portfolio data-quality notice: a security with at least one diagnosed reversal,
/// group or phantom-position finding, the kind of inconsistency, how many postings or lots it covers,
/// whether the postings remain effective and the date range of those postings or lots.
/// </summary>
/// <param name="SecurityId">Id of the affected security.</param>
/// <param name="SecurityName">Name of the affected security.</param>
/// <param name="Kind">Kind of inconsistency.</param>
/// <param name="PostingCount">Number of postings counted for this security and kind; for phantom positions, the number of discarded open lots.</param>
/// <param name="FirstDate">Earliest booking/purchase date among the counted postings or lots.</param>
/// <param name="LastDate">Latest booking/purchase date among the counted postings or lots.</param>
/// <param name="RemainsEffective">Whether the counted postings remain in the effective calculation basis.
/// <c>false</c> distinguishes eliminated anomalous reversal pairs and group-inactive fees/taxes from
/// inconsistent remnants that still affect the figures. Phantom-position rows describe a position-level
/// protection rule and use <c>true</c> because the underlying effective postings remain in return/cashflow figures.</param>
/// <returns>The result.</returns>
public sealed record PortfolioDataInconsistencyDto(
    Guid SecurityId,
    string SecurityName,
    SecurityDataInconsistencyKind Kind,
    int PostingCount,
    DateTime FirstDate,
    DateTime LastDate,
    bool RemainsEffective = true);
