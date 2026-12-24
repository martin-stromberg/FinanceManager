using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Shared posting-snapshot builder for the <see cref="SecurityReversalResolver"/> test classes.
/// </summary>
internal static class SecurityReversalResolverTestHelpers
{
    /// <summary>
    /// Builds a <see cref="SecurityPostingSnapshot"/> with a fresh deterministic id derived from
    /// <paramref name="idSeed"/>, so tests can control tie-break ordering (date, then id) explicitly.
    /// </summary>
    /// <param name="idSeed">Seed used to build a stable, ordering-relevant <see cref="Guid"/>.</param>
    /// <param name="date">Booking date.</param>
    /// <param name="type">Security posting subtype.</param>
    /// <param name="amount">Signed amount.</param>
    /// <param name="quantity">Signed quantity, or <c>null</c> for amount-only postings.</param>
    /// <param name="groupId">Posting group id; defaults to <see cref="Guid.Empty"/>.</param>
    /// <param name="reversedByPostingId">Id of the posting that reverses this one, if any.</param>
    /// <param name="reversalForPostingId">Id of the posting this one reverses, if any.</param>
    /// <param name="isPreliminary">Whether this posting is a preliminary (not-yet-booked) posting.</param>
    /// <returns>The posting snapshot.</returns>
    public static SecurityPostingSnapshot Posting(
        int idSeed,
        DateTime date,
        SecurityPostingSubType type,
        decimal amount,
        decimal? quantity,
        Guid groupId = default,
        Guid? reversedByPostingId = null,
        Guid? reversalForPostingId = null,
        bool isPreliminary = false)
        => new(
            Id(idSeed),
            date,
            type,
            amount,
            quantity,
            groupId,
            reversedByPostingId,
            reversalForPostingId,
            isPreliminary);

    /// <summary>
    /// Builds a stable <see cref="Guid"/> from a small integer seed, so tests can express explicit
    /// id-ordering tie-breaks (e.g. <c>Id(1) &lt; Id(2)</c>).
    /// </summary>
    /// <param name="seed">Seed value.</param>
    /// <returns>The deterministic id.</returns>
    public static Guid Id(int seed)
    {
        var zeros = new byte[8];
        return new Guid(seed, 0, 0, zeros);
    }

    /// <summary>
    /// Runs the real <see cref="FifoCostBasisCalculator"/> (with a <see cref="Microsoft.Extensions.Logging.Abstractions.NullLogger{T}"/>) over a
    /// resolver result's active transactions, so tests that need FIFO-derived figures (realized gains,
    /// total shares held, phantom lots) do not each spell out the calculator's construction.
    /// </summary>
    /// <param name="result">The resolver result whose <see cref="EffectiveSecurityTransactions.ActiveTransactions"/> to calculate FIFO for.</param>
    /// <returns>The FIFO cost-basis result.</returns>
    public static FifoCostBasisResult CalculateFifo(EffectiveSecurityTransactions result)
        => new FifoCostBasisCalculator(Microsoft.Extensions.Logging.Abstractions.NullLogger<FifoCostBasisCalculator>.Instance)
            .Calculate(result.ActiveTransactions);
}
