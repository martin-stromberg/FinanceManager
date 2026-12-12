using FinanceManager.Application;
using FinanceManager.Application.Attachments;
using FinanceManager.Domain.Attachments;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Attachments;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Web.Infrastructure.ApiErrors;
using FinanceManager.Web.Infrastructure.Attachments;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Mime;

namespace FinanceManager.Web.Controllers;

/// <summary>
/// Manages file and URL attachments plus their categories for the authenticated user.
/// Supports upload, listing (paged), download, update and deletion.
/// Downloads are restricted to the authenticated owner; the only anonymous exception is the
/// fixed <c>StandardSymbolCatalog</c> GUID set, which resolves to static, non user-specific
/// assets under <c>wwwroot</c> (the documented global, cross-user data pool).
/// </summary>
[ApiController]
[Route("api/attachments")]
[Produces(MediaTypeNames.Application.Json)]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class AttachmentsController : ControllerBase
{
    private const string Origin = "API_Attachment";

    private readonly IAttachmentService _service;
    private readonly IAttachmentCategoryService _cats;
    private readonly ICurrentUserService _current;
    private readonly ILogger<AttachmentsController> _logger;
    private readonly AttachmentUploadOptions _options;
    private readonly IAttachmentContentPolicy _contentPolicy;
    private readonly IStringLocalizer<AttachmentsController> _localizer;
    private readonly IWebHostEnvironment _env;

    // API page size safety cap
    private const int MaxTake = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentsController"/> class.
    /// </summary>
    /// <param name="service">The attachment service.</param>
    /// <param name="cats">The attachment category service.</param>
    /// <param name="current">The current user service.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="options">The attachment upload options.</param>
    /// <param name="contentPolicy">The server-side attachment content policy.</param>
    /// <param name="localizer">The localizer.</param>
    /// <param name="env">The web host environment used to resolve standard-symbol catalog assets under <c>wwwroot</c>.</param>
    public AttachmentsController(
        IAttachmentService service,
        IAttachmentCategoryService cats,
        ICurrentUserService current,
        ILogger<AttachmentsController> logger,
        IOptions<AttachmentUploadOptions> options,
        IAttachmentContentPolicy contentPolicy,
        IStringLocalizer<AttachmentsController> localizer,
        IWebHostEnvironment env)
    {
        _service = service;
        _cats = cats;
        _current = current;
        _logger = logger;
        _options = options.Value;
        _contentPolicy = contentPolicy;
        _localizer = localizer;
        _env = env;
    }

    /// <summary>
    /// Returns a paged list of attachments for an entity (optional filtering by category, URL/file, search term).
    /// </summary>
    /// <param name="entityKind">Attachment entity kind enum value.</param>
    /// <param name="entityId">Entity id.</param>
    /// <param name="skip">Number of items to skip.</param>
    /// <param name="take">Max items to return (capped).</param>
    /// <param name="categoryId">Optional category filter.</param>
    /// <param name="isUrl">True to filter URL attachments only, false for files only.</param>
    /// <param name="q">Optional search term (file name / url substring).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>200 OK with a <see cref="PageResult{AttachmentDto}"/> containing the attachments page, or 400 Bad Request on invalid input.</returns>
    /// <exception cref="System.ArgumentException">Thrown when provided enum values or parameters are invalid.</exception>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="400">The HTTP 400 response.</response>
    [HttpGet("{entityKind}/{entityId:guid}")]
    [ProducesResponseType(typeof(PageResult<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListAsync(short entityKind, Guid entityId, [FromQuery] int skip = 0, [FromQuery] int take = 50, [FromQuery] Guid? categoryId = null, [FromQuery] bool? isUrl = null, [FromQuery] string? q = null, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(typeof(AttachmentEntityKind), entityKind))
        {
            return BadRequest(ApiErrorDto.Create(Origin, "Err_Invalid_EntityKind", _localizer["Error_InvalidEntityKind"]));
        }
        if (skip < 0) { skip = 0; }
        if (take <= 0) { take = 50; }
        if (take > MaxTake) { take = MaxTake; }

        var items = await _service.ListAsync(_current.UserId, (AttachmentEntityKind)entityKind, entityId, skip, take, categoryId, isUrl, q, ct);
        var total = await _service.CountAsync(_current.UserId, (AttachmentEntityKind)entityKind, entityId, categoryId, isUrl, q, ct);
        var hasMore = skip + items.Count < total;
        return Ok(new PageResult<AttachmentDto> { Items = items.ToList(), HasMore = hasMore, Total = total });
    }

    /// <summary>
    /// Uploads a file or creates a URL attachment. Optionally sets category and role (e.g. Symbol).
    /// </summary>
    /// <param name="entityKind">Target entity kind.</param>
    /// <param name="entityId">Target entity id.</param>
    /// <param name="file">File content (if not a URL attachment).</param>
    /// <param name="categoryId">Optional category id.</param>
    /// <param name="url">External URL (if not a file upload).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="role">Attachment role to assign (optional).</param>
    /// <returns>200 OK with the created <see cref="AttachmentDto"/> on success, 400 Bad Request for validation issues, 500 on unexpected server error.</returns>
    /// <exception cref="ArgumentException">Thrown when the service reports invalid arguments (mapped to 400).</exception>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="400">The HTTP 400 response.</response>
    /// <response code="500">The HTTP 500 response.</response>
    [HttpPost("{entityKind}/{entityId:guid}")]
    [AttachmentUploadSizeLimit]
    [ProducesResponseType(typeof(AttachmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UploadAsync(short entityKind, Guid entityId, [FromForm] IFormFile? file, [FromForm] Guid? categoryId, [FromForm] string? url, CancellationToken ct = default, [FromQuery] AttachmentRole? role = null)
    {
        if (!Enum.IsDefined(typeof(AttachmentEntityKind), entityKind))
        {
            return BadRequest(ApiErrorDto.Create(Origin, "Err_Invalid_EntityKind", _localizer["Error_InvalidEntityKind"]));
        }

        if (file == null && string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(ApiErrorDto.Create(Origin, "Err_Invalid_FileOrUrl", _localizer["Error_FileOrUrlRequired"]));
        }

        AttachmentContentValidationResult? fileValidation = null;

        // Validation: either URL or file; if file then enforce size and mime
        if (file != null)
        {
            if (file.Length <= 0)
            {
                return BadRequest(ApiErrorDto.Create(Origin, "Err_Invalid_EmptyFile", _localizer["Error_EmptyFile"]));
            }

            var maxSizeBytes = _options.NormalizedMaxSizeBytes;
            if (file.Length > maxSizeBytes)
            {
                var limitStr = FileSizeToString(maxSizeBytes);
                var msg = string.Format(CultureInfo.CurrentUICulture, _localizer["Error_FileTooLarge"], limitStr);
                return BadRequest(ApiErrorDto.Create(Origin, "Err_OutOfRange_FileSize", msg));
            }

            fileValidation = await _contentPolicy.ValidateUploadAsync(file, ct);
            if (!fileValidation.IsAllowed)
            {
                var msg = fileValidation.ErrorMessage;
                return BadRequest(ApiErrorDto.Create(Origin, fileValidation.ErrorCode, msg));
            }
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(url))
            {
                var dto = await _service.CreateUrlAsync(_current.UserId, (AttachmentEntityKind)entityKind, entityId, url!, null, categoryId, ct);
                return Ok(dto);
            }
            else
            {
                // Determine category to use. For symbol uploads, ensure a system category 'Symbole' exists and assign it.
                Guid? useCategory = categoryId;

                if (role == AttachmentRole.Symbol)
                {
                    try
                    {
                        var cats = await _cats.ListAsync(_current.UserId, ct);
                        // Find system category by name 'Symbole' (case-insensitive)
                        var symbolCat = cats.FirstOrDefault(c => c.IsSystem && string.Equals(c.Name, "Symbole", StringComparison.OrdinalIgnoreCase));
                        if (symbolCat != null)
                        {
                            useCategory = symbolCat.Id;
                        }
                        else
                        {
                            var created = await _cats.CreateAsync(_current.UserId, "Symbole", isSystem: true, ct);
                            useCategory = created.Id;
                        }
                    }
                    catch
                    {
                        // ignore and proceed without category if creation fails
                        useCategory = categoryId;
                    }
                }

                using var stream = fileValidation?.Content ?? throw new InvalidOperationException("Attachment content validation did not provide a stream.");
                var contentType = fileValidation.ContentType ?? MediaTypeNames.Application.Octet;
                if (role.HasValue)
                {
                    var dto = await _service.UploadAsync(_current.UserId, (AttachmentEntityKind)entityKind, entityId, stream, file!.FileName, contentType, useCategory, role.Value, ct);
                    return Ok(dto);
                }
                else
                {
                    var dto = await _service.UploadAsync(_current.UserId, (AttachmentEntityKind)entityKind, entityId, stream, file!.FileName, contentType, useCategory, ct);
                    return Ok(dto);
                }
            }
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(ApiErrorFactory.FromArgumentOutOfRangeException(Origin, ex, _localizer));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiErrorFactory.FromArgumentException(Origin, ex, _localizer));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Upload attachment failed for kind={Kind} entity={Entity}", entityKind, entityId);
            return StatusCode(StatusCodes.Status500InternalServerError, ApiErrorFactory.Unexpected(Origin, _localizer));
        }
    }

    /// <summary>
    /// Downloads an attachment. The fixed standard-symbol catalog GUIDs resolve anonymously to static
    /// assets under <c>wwwroot</c> (the documented public exception). All other attachments require an
    /// authenticated owner context; anonymous requests are rejected with 401 and foreign, missing or
    /// deleted attachments are answered with 404.
    /// </summary>
    /// <param name="id">Attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>File stream as FileResult when successful; 401 for anonymous non-catalog access; 404 for missing, deleted or foreign attachments.</returns>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="401">The HTTP 401 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpGet("{id:guid}/download")]
    [AllowAnonymous] // deliberate exception: fixed StandardSymbolCatalog GUIDs are public static assets (see Docs/development.md)
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAsync(Guid id, CancellationToken ct)
    {
        // Standard-symbol catalog ids resolve to static, non user-specific assets shipped under
        // wwwroot — no attachment record exists and no authentication is required. The
        // catalog is the single documented global, cross-user data pool (see StandardSymbolCatalog
        // and Docs/development.md). Checked BEFORE the authentication logic so every existing render
        // path (api/attachments/{id}/download) works for catalog symbols too.
        if (global::FinanceManager.Shared.StandardSymbolCatalog.TryGetEntry(id, out var catalogEntry) && catalogEntry != null)
        {
            var path = Path.Combine(_env.WebRootPath, catalogEntry.AssetPath.Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(path)) { return NotFound(); }
            var contentType = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".svg" => "image/svg+xml",
                ".png" => MediaTypeNames.Image.Png,
                ".jpg" or ".jpeg" => MediaTypeNames.Image.Jpeg,
                ".gif" => MediaTypeNames.Image.Gif,
                ".webp" => "image/webp",
                _ => MediaTypeNames.Application.Octet
            };
            return PhysicalFile(path, contentType);
        }

        // Prefer authenticated current user indicator over HttpContext principal to support unit tests
        if (!_current.IsAuthenticated)
        {
            return Unauthorized();
        }

        var payload = await _service.DownloadAsync(_current.UserId, id, ct);
        if (payload == null) { return NotFound(); }
        return DownloadFile(payload.Value);
    }

    /// <summary>
    /// Deletes an attachment owned by the current user.
    /// </summary>
    /// <param name="id">Attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>204 No Content when deletion succeeded; 404 Not Found when the attachment does not exist or is not accessible.</returns>
    /// <response code="204">The HTTP 204 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
    {
        var ok = await _service.DeleteAsync(_current.UserId, id, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>
    /// Updates file name and category of an attachment.
    /// </summary>
    /// <param name="id">Attachment id.</param>
    /// <param name="req">Update payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>204 No Content when update succeeded; 404 Not Found when the attachment is not accessible.</returns>
    /// <response code="204">The HTTP 204 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] AttachmentUpdateCoreRequest req, CancellationToken ct)
    {
        var ok = await _service.UpdateCoreAsync(_current.UserId, id, req.FileName, req.CategoryId, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>
    /// Sets only the category of an attachment.
    /// </summary>
    /// <param name="id">Attachment id.</param>
    /// <param name="req">Category update request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>204 No Content when update succeeded; 404 Not Found when the attachment is not accessible.</returns>
    /// <response code="204">The HTTP 204 response.</response>
    /// <response code="404">The HTTP 404 response.</response>
    [HttpPut("{id:guid}/category")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCategoryAsync(Guid id, [FromBody] AttachmentUpdateCategoryRequest req, CancellationToken ct)
    {
        var ok = await _service.UpdateCategoryAsync(_current.UserId, id, req.CategoryId, ct);
        return ok ? NoContent() : NotFound();
    }

    /// <summary>
    /// Lists all categories of the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>200 OK with a list of <see cref="AttachmentCategoryDto"/>.</returns>
    /// <response code="200">The HTTP 200 response.</response>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<AttachmentCategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCategoriesAsync(CancellationToken ct)
        => Ok(await _cats.ListAsync(_current.UserId, ct));

    /// <summary>
    /// Creates a new attachment category.
    /// </summary>
    /// <param name="req">Category creation request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>201 Created with the created <see cref="AttachmentCategoryDto"/>, or 400 Bad Request when invalid.</returns>
    /// <exception cref="ArgumentException">Thrown when the provided name is invalid (mapped to 400).</exception>
    /// <response code="201">The HTTP 201 response.</response>
    /// <response code="400">The HTTP 400 response.</response>
    [HttpPost("categories")]
    [ProducesResponseType(typeof(AttachmentCategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCategoryAsync([FromBody] AttachmentCreateCategoryRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var dto = await _cats.CreateAsync(_current.UserId, req.Name.Trim(), ct);
            // Avoid CreatedAtAction routing issues; return Created with list endpoint as location
            return Created($"api/attachments/categories", dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiErrorDto.Create(Origin, "Err_Invalid_Category", ex.Message));
        }
    }

    /// <summary>
    /// Updates the name of an attachment category.
    /// </summary>
    /// <param name="id">Category id.</param>
    /// <param name="req">Update payload containing new name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>200 OK with the updated <see cref="AttachmentCategoryDto"/>, 400 Bad Request for invalid input, 409 Conflict when update is not allowed.</returns>
    /// <exception cref="ArgumentException">Thrown when input is invalid (mapped to 400).</exception>
    /// <exception cref="InvalidOperationException">Thrown when update conflicts with server rules (mapped to 409).</exception>
    /// <response code="200">The HTTP 200 response.</response>
    /// <response code="400">The HTTP 400 response.</response>
    /// <response code="409">The HTTP 409 response.</response>
    [HttpPut("categories/{id:guid}")]
    [ProducesResponseType(typeof(AttachmentCategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCategoryNameAsync(Guid id, [FromBody] AttachmentUpdateCategoryNameRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var dto = await _cats.UpdateAsync(_current.UserId, id, req.Name.Trim(), ct);
            if (dto is null) return NotFound();
            return Ok(dto);
        }
        catch (InvalidOperationException ex)
        {
            const string code = "Err_Conflict";
            var entry = _localizer[$"{Origin}_{code}"];
            var message = entry.ResourceNotFound ? ex.Message : entry.Value;
            return Conflict(ApiErrorDto.Create(Origin, code, message));
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(ApiErrorFactory.FromArgumentOutOfRangeException(Origin, ex, _localizer));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiErrorFactory.FromArgumentException(Origin, ex, _localizer));
        }
    }

    /// <summary>
    /// Deletes a category if allowed (e.g. not system protected).
    /// </summary>
    /// <param name="id">Category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>204 No Content when deletion succeeded; 404 Not Found when category does not exist; 409 Conflict when deletion is forbidden.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the category cannot be deleted due to business rules (mapped to 409).</exception>
    /// <response code="204">The HTTP 204 response.</response>
    /// <response code="409">The HTTP 409 response.</response>
    [HttpDelete("categories/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCategoryAsync(Guid id, CancellationToken ct)
    {
        try
        {
            var ok = await _cats.DeleteAsync(_current.UserId, id, ct);
            return ok ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            const string code = "Err_Conflict";
            var entry = _localizer[$"{Origin}_{code}"];
            var message = entry.ResourceNotFound ? ex.Message : entry.Value;
            return Conflict(ApiErrorDto.Create(Origin, code, message));
        }
    }

    private static string FileSizeToString(long bytes)
    {
        const long oneMb = 1024 * 1024;
        if (bytes % oneMb == 0)
        {
            return string.Format(CultureInfo.CurrentUICulture, "{0} MB", bytes / oneMb);
        }

        return string.Format(CultureInfo.CurrentUICulture, "{0:N0} bytes", bytes);
    }

    private FileStreamResult DownloadFile((Stream Content, string FileName, string ContentType) payload)
    {
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(payload.Content, _contentPolicy.NormalizeDownloadContentType(payload.ContentType), payload.FileName);
    }
}
