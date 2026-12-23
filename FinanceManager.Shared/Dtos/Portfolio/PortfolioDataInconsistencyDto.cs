using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// One row of the portfolio data-quality notice: a security with at least one unresolved or
/// contradictory reversal remnant (or a phantom position), the kind of inconsistency, how many
/// postings it covers and the date range of those postings.
/// </summary>
/// <param name="SecurityId">Id of the affected security.</param>
/// <param name="SecurityName">Name of the affected security.</param>
/// <param name="Kind">Kind of inconsistency.</param>
/// <param name="PostingCount">Number of postings counted for this security and kind.</param>
/// <param name="FirstDate">Earliest booking date among the counted postings.</param>
/// <param name="LastDate">Latest booking date among the counted postings.</param>
/// <returns>The result.</returns>
public sealed record PortfolioDataInconsistencyDto(
    Guid SecurityId,
    string SecurityName,
    SecurityDataInconsistencyKind Kind,
    int PostingCount,
    DateTime FirstDate,
    DateTime LastDate);
