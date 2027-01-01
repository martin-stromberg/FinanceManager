using System.Globalization;
using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Creates the minimal service-provider environment required by list view models in unit tests.
/// </summary>
public static class ViewModelTestServices
{
    /// <summary>
    /// Creates a service provider with an authenticated current user, the supplied API client, navigation and resource-backed localization.
    /// </summary>
    /// <param name="api">API client instance or mock to register.</param>
    /// <returns>A service provider for view-model unit tests.</returns>
    public static IServiceProvider Create(IApiClient api)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        services.AddSingleton(api);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(ResourceBackedLocalizer<>));
        return services.BuildServiceProvider();
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public string? PreferredLanguage => "de";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager()
        {
            Initialize("http://localhost/", "http://localhost/");
        }

        protected override void NavigateToCore(string uri, bool forceLoad) { }
    }

    private sealed class ResourceBackedLocalizer<T> : IStringLocalizer<T>
    {
        private static readonly PagesStringLocalizer RealPagesLocalizer = new();

        public LocalizedString this[string name]
            => typeof(T) == typeof(FinanceManager.Web.Pages)
                ? RealPagesLocalizer[name]
                : new LocalizedString(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments]
            => typeof(T) == typeof(FinanceManager.Web.Pages)
                ? RealPagesLocalizer[name, arguments]
                : new LocalizedString(name, name, resourceNotFound: true);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
            => typeof(T) == typeof(FinanceManager.Web.Pages)
                ? RealPagesLocalizer.GetAllStrings(includeParentCultures)
                : Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }
}
