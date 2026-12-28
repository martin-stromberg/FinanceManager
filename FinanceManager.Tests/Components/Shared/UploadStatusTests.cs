using Bunit;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components.Shared;

/// <summary>
/// Covers the error rendering of <see cref="UploadStatus"/> for upload-specific failures.
/// </summary>
public sealed class UploadStatusTests : BunitContext
{
    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }

    /// <summary>
    /// The component renders the upload-specific error even when the generic view-model error is empty,
    /// which is the state after the post-import list reload has reset generic error state.
    /// </summary>
    [Fact]
    public void Render_UploadErrorWithoutGenericError_ShowsUploadError()
    {
        Services.AddSingleton<FinanceManager.Web.Services.IFmCssVarsInterop, FinanceManager.Tests.TestHelpers.NoOpFmCssVarsInterop>();
        Services.AddSingleton(typeof(IStringLocalizer<>), typeof(PassthroughLocalizer<>));
        var localizedError = new FinanceManager.Web.Services.PagesStringLocalizer()["Err_RequestEntityTooLarge"];
        Assert.False(localizedError.ResourceNotFound);
        var vmMock = new Mock<IUploadFilesViewModel>();
        vmMock.SetupGet(x => x.UploadError).Returns(localizedError.Value);
        vmMock.SetupGet(x => x.LastError).Returns((string?)null);

        var cut = Render<UploadStatus>(parameters => parameters.Add(p => p.ViewModel, vmMock.Object));

        var alert = cut.Find(".upload-status-alert");
        Assert.Contains(localizedError.Value, alert.TextContent, StringComparison.Ordinal);
    }
}
