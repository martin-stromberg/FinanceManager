namespace FinanceManager.Domain.Postings;

/// <summary>
/// Selects which posting date is used for period assignment and range filtering.
/// </summary>
public enum PostingDateKind
{
    /// <summary>The booking date (default; the reconciliation reference case closed cent-exact on booking dates).</summary>
    Booking = 0,

    /// <summary>The valuta (value) date.</summary>
    Valuta = 1
}
