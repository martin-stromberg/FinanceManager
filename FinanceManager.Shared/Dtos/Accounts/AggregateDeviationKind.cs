namespace FinanceManager.Shared.Dtos.Accounts
{
    /// <summary>
    /// Kind of deviation of a single posting aggregate period value.
    /// </summary>
    public enum AggregateDeviationKind
    {
        /// <summary>Aggregate row exists with a wrong amount.</summary>
        WrongAmount,
        /// <summary>Aggregate row is missing although postings require it.</summary>
        Missing,
        /// <summary>Aggregate row exists although no postings require it.</summary>
        Surplus,
        /// <summary>Aggregate value (or one of its dimensions) could not be read.</summary>
        Unreadable
    }
}
