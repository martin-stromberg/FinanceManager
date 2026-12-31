using FinanceManager.Application;
using FinanceManager.Application.Portfolio;
using FinanceManager.Application.Securities;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceManager.Web.Controllers;

/// <summary>
/// REST endpoints for user-owned manually entered foreign-exchange rates. The endpoints are scoped
/// to the authenticated user and never write to the global reference-rate pool.
/// </summary>
[ApiController]
[Route("api/currency-exchange-rates/manual")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class ManualCurrencyExchangeRatesController : ControllerBase
{
    private readonly IManualCurrencyExchangeRateService _manualRates;
    private readonly IPortfolioAnalysisReportCacheService _portfolioCache;
    private readonly ICurrentUserService _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="ManualCurrencyExchangeRatesController"/> class.
    /// </summary>
    /// <param name="manualRates">Service used to persist user-owned manual FX rates.</param>
    /// <param name="portfolioCache">Portfolio report cache invalidated after manual-rate changes.</param>
    /// <param name="current">Service that provides information about the currently authenticated user.</param>
    public ManualCurrencyExchangeRatesController(
        IManualCurrencyExchangeRateService manualRates,
        IPortfolioAnalysisReportCacheService portfolioCache,
        ICurrentUserService current)
    {
        _manualRates = manualRates;
        _portfolioCache = portfolioCache;
        _current = current;
    }

    /// <summary>
    /// Returns all manual foreign-exchange rates owned by the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>200 OK with the user's manual rates.</returns>
    /// <response code="200">Returns the user's manual rates.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ManualCurrencyExchangeRateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAsync(CancellationToken ct)
        => Ok(await _manualRates.ListAsync(_current.UserId, ct));

    /// <summary>
    /// Creates or corrects a manual foreign-exchange rate for the current user and invalidates the
    /// user's portfolio analysis report cache so the next report uses the corrected information.
    /// </summary>
    /// <param name="request">Manual exchange-rate payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>200 OK with the persisted rate, or 400 Bad Request for invalid input.</returns>
    /// <response code="200">Manual rate persisted and portfolio cache invalidated.</response>
    /// <response code="400">Request payload failed validation.</response>
    [HttpPut]
    [ProducesResponseType(typeof(ManualCurrencyExchangeRateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertAsync([FromBody] ManualCurrencyExchangeRateRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) { return ValidationProblem(ModelState); }

        try
        {
            var saved = await _manualRates.UpsertAsync(_current.UserId, request, ct);
            await _portfolioCache.InvalidateCacheAsync(_current.UserId, ct);
            return Ok(saved);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return ValidationProblem(ModelState);
        }
    }
}
