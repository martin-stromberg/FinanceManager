using FinanceManager.Application.Securities;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Deterministic <see cref="IFxRateService"/> test double with optional call counting and a
/// delegate-controlled resolution result.
/// </summary>
public sealed class TestFxRateService : IFxRateService
{
    private readonly Func<string, DateTime, FxRate?> _handler;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestFxRateService"/> class.
    /// </summary>
    /// <param name="handler">Resolution handler receiving normalized test input; return <c>null</c> to simulate a missing rate.</param>
    public TestFxRateService(Func<string, DateTime, FxRate?> handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Gets the number of rate-resolution calls observed by this test double.
    /// </summary>
    public int CallCount { get; private set; }

    /// <summary>
    /// Creates a test double that returns the fixed EUR identity rate for every request.
    /// </summary>
    /// <returns>A EUR-only deterministic FX service.</returns>
    public static TestFxRateService EurIdentity()
        => new((currency, date) => new FxRate(date.Date, 1m, "Fixed"));

    /// <inheritdoc />
    public Task<FxRate?> GetRateAsync(string currencyCode, DateTime date, CancellationToken ct)
    {
        CallCount++;
        return Task.FromResult(_handler(currencyCode.Trim().ToUpperInvariant(), date.Date));
    }
}
