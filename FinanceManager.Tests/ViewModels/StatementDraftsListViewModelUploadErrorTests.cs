using System.Globalization;
using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers upload-specific error state of the statement-draft inbox independently from generic list-load errors.
/// </summary>
public sealed class StatementDraftsListViewModelUploadErrorTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; } = "de";
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager()
        {
            Initialize("http://localhost/", "http://localhost/");
        }

        protected override void NavigateToCore(string uri, bool forceLoad) { }
    }

    private sealed class ThrowingBrowserFile : IBrowserFile
    {
        public ThrowingBrowserFile(string name, long size)
        {
            Name = name;
            Size = size;
        }

        public string Name { get; }
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size { get; }
        public string ContentType => "application/octet-stream";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new IOException("simulated client file-open failure");
        }
    }

    private static StatementDraftsListViewModel CreateViewModel(Mock<IApiClient> apiMock)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddSingleton(apiMock.Object);
        return new StatementDraftsListViewModel(services.BuildServiceProvider());
    }

    private static UiRibbonAction FindImportAction(StatementDraftsListViewModel vm)
        => vm.GetRibbonRegisters(new PagesStringLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == "Import");

    private static string RequiredLocalized(string key)
    {
        var localized = new PagesStringLocalizer()[key];
        Assert.False(localized.ResourceNotFound, $"Missing Pages resource '{key}'.");
        return localized.Value;
    }

    /// <summary>
    /// An upload exception is kept in the upload-specific error state when the import flow reloads the
    /// draft list, so the user still sees why no draft was created even though the reload itself succeeds.
    /// The exception detail itself is not shown as an unlocalized user message.
    /// </summary>
    [Fact]
    public async Task LoadAsync_AfterUploadFailure_KeepsLocalizedUploadErrorVisible()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "too-large.pdf", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("file too large"));
        apiMock
            .Setup(x => x.StatementDrafts_ListOpenAsync(0, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StatementDraftDto>());

        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        var expected = RequiredLocalized("Error_StatementDraftUploadFailed");

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "too-large.pdf") }, CancellationToken.None);
        Assert.Equal(expected, vm.UploadError);

        await vm.LoadAsync();

        Assert.Equal(expected, vm.UploadError);
        Assert.Null(vm.LastError);
        Assert.False(vm.HasLoadError);
    }

    /// <summary>
    /// A structured invalid-file failure is resolved through its machine-readable error code and the
    /// real page resources instead of passing the server detail text through as-is.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_InvalidFileCode_UsesLocalizedResourceInsteadOfServerText()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastError).Returns("File required");
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_Invalid_File");
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "empty.csv", It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftUploadResult?)null);
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream();

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "empty.csv") }, CancellationToken.None);

        Assert.Equal(RequiredLocalized("Err_Invalid_File"), vm.UploadError);
        Assert.NotEqual("File required", vm.UploadError);
    }

    /// <summary>
    /// A file-size rejection is resolved through the machine-readable 413 error code rather than through
    /// an arbitrary server text or reason phrase.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_RequestEntityTooLargeCode_UsesLocalizedResourceInsteadOfServerText()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastError).Returns("Upload limit exceeded");
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_RequestEntityTooLarge");
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "too-large.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftUploadResult?)null);
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "too-large.pdf") }, CancellationToken.None);

        Assert.Equal(RequiredLocalized("Err_RequestEntityTooLarge"), vm.UploadError);
        Assert.NotEqual("Upload limit exceeded", vm.UploadError);
    }

    /// <summary>
    /// An unhandled HTML-500 response is reduced to the localized unhandled-error resource; the English
    /// reason phrase carried by the API client remains diagnostics only and is not displayed.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_UnhandledErrorCode_UsesLocalizedUnhandledResource()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastError).Returns("Internal Server Error");
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Error_Unhandled");
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "broken.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftUploadResult?)null);
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "broken.pdf") }, CancellationToken.None);

        Assert.Equal(RequiredLocalized("Error_Unhandled"), vm.UploadError);
        Assert.NotEqual("Internal Server Error", vm.UploadError);
    }

    /// <summary>
    /// A server-declined upload without response details falls back to a localized upload-error message.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_NullResultWithoutApiError_UsesLocalizedUploadFallback()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "empty.csv", It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftUploadResult?)null);
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream();

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "empty.csv") }, CancellationToken.None);

        Assert.Equal(RequiredLocalized("Error_StatementDraftUploadFailed"), vm.UploadError);
    }


    /// <summary>
    /// A transport exception has no current server response and must therefore use the generic localized
    /// upload failure even when the API client still carries an older structured error code.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_TransportExceptionWithStaleErrorCode_UsesGenericLocalizedUploadFallback()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastError).Returns("Upload limit exceeded");
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_RequestEntityTooLarge");
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "network.pdf", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("simulated transport failure"));
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "network.pdf") }, CancellationToken.None);

        Assert.Equal(RequiredLocalized("Error_StatementDraftUploadFailed"), vm.UploadError);
        Assert.NotEqual(RequiredLocalized("Err_RequestEntityTooLarge"), vm.UploadError);
    }

    /// <summary>
    /// Structured upload error codes resolve against the real German and English page resources for the
    /// active UI culture, never against the transport detail text.
    /// </summary>
    /// <param name="culture">The UI culture active during the upload.</param>
    /// <param name="errorCode">The structured error code reported by the API client.</param>
    [Theory]
    [InlineData("de-DE", "Err_Invalid_File")]
    [InlineData("en-US", "Err_Invalid_File")]
    [InlineData("de-DE", "Err_RequestEntityTooLarge")]
    [InlineData("en-US", "Err_RequestEntityTooLarge")]
    public async Task UploadFilesAsync_StructuredErrorCode_UsesRealResourceForUiCulture(string culture, string errorCode)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            var apiMock = new Mock<IApiClient>();
            apiMock.SetupGet(x => x.LastError).Returns("raw transport detail");
            apiMock.SetupGet(x => x.LastErrorCode).Returns(errorCode);
            apiMock
                .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "failed.bin", It.IsAny<CancellationToken>()))
                .ReturnsAsync((StatementDraftUploadResult?)null);
            var vm = CreateViewModel(apiMock);
            var uploadVm = (IUploadFilesViewModel)vm;
            await using var stream = new MemoryStream(new byte[] { 1 });

            _ = await uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "failed.bin") }, CancellationToken.None);

            var expected = RequiredLocalized(errorCode);
            Assert.Equal(expected, vm.UploadError);
            Assert.NotEqual(errorCode, vm.UploadError);
            Assert.NotEqual("raw transport detail", vm.UploadError);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    /// <summary>
    /// Client-side file-open failures caused by the browser-side size limit are caught in the upload
    /// orchestration and surfaced through the real German or English resource for the user interface culture.
    /// </summary>
    /// <param name="culture">The UI culture active during the upload.</param>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    public async Task ImportFileCallback_OpenReadStreamSizeFailure_UsesRealLocalizedResource(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            var apiMock = new Mock<IApiClient>();
            var vm = CreateViewModel(apiMock);
            var importAction = FindImportAction(vm);
            var file = new ThrowingBrowserFile("too-large.pdf", 10_000_001);
            var args = new InputFileChangeEventArgs(new IBrowserFile[] { file });
            var expected = RequiredLocalized("Err_RequestEntityTooLarge");

            Assert.NotNull(importAction.FileCallback);
            await importAction.FileCallback!(args);

            Assert.Equal(expected, vm.UploadError);
            apiMock.Verify(
                x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }
}
