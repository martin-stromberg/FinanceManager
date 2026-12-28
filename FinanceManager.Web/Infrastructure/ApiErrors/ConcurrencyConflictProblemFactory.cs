using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FinanceManager.Web.Infrastructure.ApiErrors;

/// <summary>
/// Builds the stable HTTP 409 ProblemDetails contract for retryable database concurrency conflicts.
/// The machine-readable extensions are <c>code = Err_ConcurrencyConflict</c> and
/// <c>retryable = true</c>; <c>traceId</c> correlates the response with server diagnostics.
/// </summary>
internal static class ConcurrencyConflictProblemFactory
{
    /// <summary>Stable machine-readable conflict code.</summary>
    public const string Code = "Err_ConcurrencyConflict";

    /// <summary>
    /// Creates the problem payload for a retryable concurrency conflict.
    /// </summary>
    /// <param name="detail">Safe operation-specific detail text.</param>
    /// <param name="traceId">Optional HTTP trace identifier.</param>
    /// <returns>The populated problem details instance.</returns>
    public static ProblemDetails Create(string detail, string? traceId)
    {
        var problem = new ProblemDetails
        {
            Type = "https://financemanager/errors/concurrency-conflict",
            Title = "Concurrency conflict",
            Status = StatusCodes.Status409Conflict,
            Detail = detail
        };
        problem.Extensions["code"] = Code;
        problem.Extensions["retryable"] = true;
        if (!string.IsNullOrWhiteSpace(traceId))
        {
            problem.Extensions["traceId"] = traceId;
        }
        return problem;
    }

    /// <summary>
    /// Creates a 409 object result with the retryable concurrency conflict payload.
    /// </summary>
    /// <param name="detail">Safe operation-specific detail text.</param>
    /// <param name="traceId">Optional HTTP trace identifier.</param>
    /// <returns>The HTTP 409 result.</returns>
    public static ObjectResult CreateResult(string detail, string? traceId)
        => new(Create(detail, traceId)) { StatusCode = StatusCodes.Status409Conflict };
}
