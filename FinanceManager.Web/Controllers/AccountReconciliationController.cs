using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.Mappings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Mime;

namespace FinanceManager.Web.Controllers;

/// <summary>
/// Read-only endpoints of the one-time account reconciliation protocol of the current user.
/// The owner user id always comes from the auth context, never from client input; data of other
/// users is never visible, also not for administrators.
/// </summary>
[ApiController]
[Route("api/accounts/reconciliation")]
[Produces(MediaTypeNames.Application.Json)]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class AccountReconciliationController : ControllerBase
{
    private readonly IAccountReconciliationService _reconciliation;
    private readonly ICurrentUserService _current;
    private readonly ILogger<AccountReconciliationController> _logger;

    /// <summary>
    /// Creates a new instance of <see cref="AccountReconciliationController"/>.
    /// </summary>
    /// <param name="reconciliation">Service providing the owner-filtered protocol read queries.</param>
    /// <param name="current">Service providing information about the current user.</param>
    /// <param name="logger">Logger instance for the controller.</param>
    public AccountReconciliationController(IAccountReconciliationService reconciliation, ICurrentUserService current, ILogger<AccountReconciliationController> logger)
    {
        _reconciliation = reconciliation;
        _current = current;
        _logger = logger;
    }

    /// <summary>
    /// Returns the reconciliation run of the current user.
    /// </summary>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>HTTP 200 with the <see cref="AccountReconciliationRunDto"/>; HTTP 404 when the user has no run.</returns>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpGet]
    [ProducesResponseType(typeof(AccountReconciliationRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRunAsync(CancellationToken ct = default)
    {
        try
        {
            var run = await _reconciliation.GetRunAsync(_current.UserId, ct);
            return run == null ? NotFound() : Ok(run.ToDto());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get reconciliation run failed");
            return Problem("Unexpected error", statusCode: 500);
        }
    }

    /// <summary>
    /// Returns a page of the protocol entries of the current user's run, accounts with deviations first.
    /// </summary>
    /// <param name="skip">Number of items to skip for paging; must be zero or positive.</param>
    /// <param name="take">Maximum number of items to return; must be between 1 and 200.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>HTTP 200 with a list of <see cref="AccountReconciliationEntryDto"/>.</returns>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="400">The HTTP 400 response.</response>
    [HttpGet("entries")]
    [ProducesResponseType(typeof(IReadOnlyList<AccountReconciliationEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListEntriesAsync([FromQuery] int skip = 0, [FromQuery] int take = 100, CancellationToken ct = default)
    {
        try
        {
            var (entries, _) = await _reconciliation.GetEntriesAsync(_current.UserId, skip, take, ct);
            return Ok(entries.Select(e => e.ToDto()).ToList());
        }
        catch (ArgumentOutOfRangeException ex) when (ex.ParamName is "skip" or "take")
        {
            return BadRequest(new { error = "Err_Invalid_Paging", message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "List reconciliation entries failed");
            return Problem("Unexpected error", statusCode: 500);
        }
    }

    /// <summary>
    /// Returns one protocol entry of the current user. The protocol detail view uses it to display
    /// the account context (name, balances, difference and deviation counts) of the period values.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry; must belong to the current user.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>
    /// HTTP 200 with the <see cref="AccountReconciliationEntryDto"/>; HTTP 404 when the entry does
    /// not exist or belongs to another user.
    /// </returns>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpGet("entries/{entryId:guid}")]
    [ProducesResponseType(typeof(AccountReconciliationEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        try
        {
            var entry = await _reconciliation.GetEntryAsync(_current.UserId, entryId, ct);
            return entry == null ? NotFound() : Ok(entry.ToDto());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get reconciliation entry failed");
            return Problem("Unexpected error", statusCode: 500);
        }
    }

    /// <summary>
    /// Returns the diverging aggregate period values of one protocol entry of the current user.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry; must belong to the current user.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>
    /// HTTP 200 with a list of <see cref="AccountReconciliationAggregateEntryDto"/> (empty when no
    /// period values were corrected); HTTP 404 when the entry does not exist or belongs to another user.
    /// </returns>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpGet("entries/{entryId:guid}/aggregates")]
    [ProducesResponseType(typeof(IReadOnlyList<AccountReconciliationAggregateEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListAggregatesAsync(Guid entryId, CancellationToken ct = default)
    {
        try
        {
            var details = await _reconciliation.GetAggregateDetailsAsync(_current.UserId, entryId, ct);
            if (details.Count == 0 && !await _reconciliation.EntryExistsAsync(_current.UserId, entryId, ct))
            {
                return NotFound();
            }
            return Ok(details.Select(d => d.ToDto()).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "List reconciliation aggregate details failed");
            return Problem("Unexpected error", statusCode: 500);
        }
    }
}
