using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Net;
using System.Text;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers load-error reporting of the statement-draft inbox when the draft list cannot be loaded.
/// </summary>
public sealed class StatementDraftsListViewModelLoadErrorTests
{
    private sealed class DelegateHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }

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

    private static HttpClient CreateHttpClient(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        return new HttpClient(new DelegateHandler(responder)) { BaseAddress = new Uri("http://localhost") };
    }

    /// <summary>
    /// An unexpected HTTP failure without a structured API error code uses the localized unhandled-error
    /// resource instead of exposing the raw HTTP reason phrase.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_DraftListRequestFailsWithoutErrorCode_UsesLocalizedUnhandledError()
    {
        var client = CreateHttpClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(string.Empty, Encoding.UTF8, "application/json")
        });
        var api = new ApiClient(client);
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddSingleton<IApiClient>(api);
        var vm = new StatementDraftsListViewModel(services.BuildServiceProvider());

        await vm.InitializeAsync();

        var expected = new PagesStringLocalizer()["Error_Unhandled"];
        Assert.False(expected.ResourceNotFound);
        Assert.True(vm.HasLoadError);
        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.DoesNotContain("Internal Server Error", vm.LastError, StringComparison.Ordinal);
        Assert.Empty(vm.Items);
    }
}
