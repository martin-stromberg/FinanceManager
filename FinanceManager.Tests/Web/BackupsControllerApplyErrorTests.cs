using System.Globalization;
using FinanceManager.Application;
using FinanceManager.Application.Backups;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Web.Controllers;
using Controller = FinanceManager.Web.Controllers.Controller;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web;

/// <summary>
/// Guards the error contract of the synchronous legacy restore endpoint (review finding: a capture
/// abort carried the raw English technical diagnostic as the displayable <c>ApiErrorDto.message</c>).
/// With a machine-readable error code the controller must answer with the server-side localized,
/// state-truthful text from the controller resources — never with the technical service diagnostic;
/// without a localizable resource the message is omitted because the client localizes the code itself.
/// </summary>
public sealed class BackupsControllerApplyErrorTests : IDisposable
{
    private readonly CultureInfo _previousCulture;
    private readonly CultureInfo _previousUiCulture;

    /// <summary>
    /// Pins the request culture to English so the satellite resource resolution is deterministic.
    /// </summary>
    public BackupsControllerApplyErrorTests()
    {
        _previousCulture = CultureInfo.CurrentCulture;
        _previousUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = new CultureInfo("en");
        CultureInfo.CurrentUICulture = new CultureInfo("en");
    }

    /// <summary>
    /// Restores the previous thread cultures.
    /// </summary>
    public void Dispose()
    {
        CultureInfo.CurrentCulture = _previousCulture;
        CultureInfo.CurrentUICulture = _previousUiCulture;
    }

    private static IStringLocalizer<Controller> CreateRealControllerLocalizer()
    {
        // the productive resolution shape: ResourcesPath "Resources" against the compiled Web
        // resources — a missing key or satellite would make the lookup report ResourceNotFound
        var factory = new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }),
            NullLoggerFactory.Instance);
        return new StringLocalizer<Controller>(factory);
    }

    private static BackupsController CreateController(BackupApplyResult applyResult, IStringLocalizer<Controller> localizer)
    {
        var userId = Guid.NewGuid();
        var svc = new Mock<IBackupService>();
        svc.Setup(s => s.ApplyAsync(
                userId,
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                false,
                It.IsAny<Action<string, int, int, int, int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(applyResult);
        var current = new Mock<ICurrentUserService>();
        current.SetupGet(c => c.UserId).Returns(userId);
        var taskManager = new Mock<IBackgroundTaskManager>();
        return new BackupsController(svc.Object, current.Object, taskManager.Object, localizer);
    }

    /// <summary>
    /// A capture-incomplete import failure with a machine-readable error code must carry the
    /// localized, state-truthful user text — and must not expose the raw English technical
    /// diagnostic of the service as the displayable message.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task ApplyAsync_ShouldReturnLocalizedMessage_WhenImportFailsWithErrorCode()
    {
        const string rawTechnical = "The baseline capture is incomplete: 1 account(s) could not be captured because of sustained concurrent writes. No data was changed; retry the operation when the conflicting writes have ended.";
        var result = BackupApplyResult.ImportFailed(rawTechnical, "Err_Backup_RestoreInterruptedAfterImport");
        var controller = CreateController(result, CreateRealControllerLocalizer());

        var action = await controller.ApplyAsync(Guid.NewGuid(), null, TestContext.Current.CancellationToken);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_Backup_RestoreInterruptedAfterImport", error.code);
        Assert.NotNull(error.message);
        Assert.DoesNotContain("baseline capture", error.message!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("No data was changed", error.message, StringComparison.Ordinal);
        // the localized text is the state-truthful user explanation from the controller resources
        Assert.Contains("restore", error.message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("interrupted", error.message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Without a machine-readable error code the endpoint keeps the service diagnostic as the
    /// fallback message (unchanged legacy behavior for uncoded failures).
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task ApplyAsync_ShouldKeepDiagnosticMessage_WhenImportFailsWithoutErrorCode()
    {
        var result = BackupApplyResult.ImportFailed("some uncoded import failure");
        var controller = CreateController(result, CreateRealControllerLocalizer());

        var action = await controller.ApplyAsync(Guid.NewGuid(), null, TestContext.Current.CancellationToken);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_Backup_ImportFailed", error.code);
        Assert.Equal("some uncoded import failure", error.message);
    }

    /// <summary>
    /// German culture resolution: the same capture abort answers with the German resource text.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task ApplyAsync_ShouldReturnGermanMessage_WhenCultureIsGerman()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de");
        CultureInfo.CurrentUICulture = new CultureInfo("de");
        var result = BackupApplyResult.ImportFailed("raw technical diagnostic", "Err_Backup_RestoreAbortedBeforeChanges");
        var controller = CreateController(result, CreateRealControllerLocalizer());

        var action = await controller.ApplyAsync(Guid.NewGuid(), null, TestContext.Current.CancellationToken);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_Backup_RestoreAbortedBeforeChanges", error.code);
        Assert.NotNull(error.message);
        Assert.Contains("Wiederherstellung", error.message!, StringComparison.Ordinal);
        Assert.NotEqual("raw technical diagnostic", error.message);
    }
}
