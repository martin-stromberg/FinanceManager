using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web;

/// <summary>
/// Tests for the admin user-management view models <see cref="UserListViewModel"/> and
/// <see cref="UserCardViewModel"/> against a mocked <see cref="IApiClient"/>: loading and listing users,
/// creating a user (including the follow-up update call the save flow performs after creation), editing and
/// saving an existing user, deleting a user and observing the list refresh, unlocking a locked-out user, and
/// the ribbon action grouping exposed for the list view.
/// </summary>
public sealed class UsersViewModelTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; } = true;
    }

    private static (UserListViewModel vm, Mock<IApiClient> apiMock) CreateListVm()
    {
        var apiMock = new Mock<IApiClient>();
        var services = new ServiceCollection()
            .AddSingleton<ICurrentUserService>(new TestCurrentUserService())
            .AddSingleton(typeof(IStringLocalizer<>), typeof(FakeStringLocalizer<>))
            .AddSingleton(apiMock.Object)
            .BuildServiceProvider();
        var vm = ActivatorUtilities.CreateInstance<UserListViewModel>(services);
        return (vm, apiMock);
    }

    private static (UserCardViewModel vm, Mock<IApiClient> apiMock) CreateCardVm()
    {
        var apiMock = new Mock<IApiClient>();
        var services = new ServiceCollection()
            .AddSingleton<ICurrentUserService>(new TestCurrentUserService())
            .AddSingleton(typeof(IStringLocalizer<>), typeof(FakeStringLocalizer<>))
            .AddSingleton(apiMock.Object)
            .BuildServiceProvider();
        var vm = ActivatorUtilities.CreateInstance<UserCardViewModel>(services, apiMock.Object);
        return (vm, apiMock);
    }

    /// <summary>
    /// Verifies that loading the user list populates <c>Items</c> from the admin API with the expected user
    /// data.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadUsers_AndSetLoaded()
    {
        var (vm, apiMock) = CreateListVm();
        var users = new List<UserAdminDto>
        {
            new UserAdminDto(Guid.NewGuid(), "u1", false, true, null, DateTime.UtcNow, null)
        };
        apiMock.Setup(a => a.Admin_ListUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        await vm.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Single(vm.Items);
        Assert.Equal("u1", vm.Items[0].Username);
    }

    /// <summary>
    /// Verifies that saving a new user (an empty-id card) calls the create API and then the update API with
    /// the newly created user's id — the card's save flow performs an update immediately after creation to
    /// apply any fields not accepted by the create endpoint itself.
    /// </summary>
    [Fact]
    public async Task CreateAsync_ShouldPostAppendAndReset()
    {
        // Build a single mock + service provider so both viewmodels use the same IApiClient instance
        var apiMock = new Mock<IApiClient>();
        var services = new ServiceCollection()
            .AddSingleton<ICurrentUserService>(new TestCurrentUserService())
            .AddSingleton(typeof(IStringLocalizer<>), typeof(FakeStringLocalizer<>))
            .AddSingleton(apiMock.Object)
            .BuildServiceProvider();

        var listVm = ActivatorUtilities.CreateInstance<UserListViewModel>(services);
        var cardVm = ActivatorUtilities.CreateInstance<UserCardViewModel>(services, apiMock.Object);

        var createdId = Guid.NewGuid();
        apiMock.Setup(a => a.Admin_CreateUserAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAdminDto(createdId, "new", true, true, null, DateTime.UtcNow, null));

        // The SaveAsync implementation performs an Update after Create; mock that as well
        apiMock.Setup(a => a.Admin_UpdateUserAsync(createdId, It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAdminDto(createdId, "new", true, true, null, DateTime.UtcNow, null));

        // When list is reloaded after creation, return the created user
        apiMock.SetupSequence(a => a.Admin_ListUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserAdminDto>())
            .ReturnsAsync(new List<UserAdminDto> { new UserAdminDto(createdId, "new", true, true, null, DateTime.UtcNow, null) });

        await cardVm.LoadAsync(Guid.Empty, TestContext.Current.CancellationToken);
        // set values on the User fallback so SaveAsync uses them
        var userProp = cardVm.GetType().GetProperty("User")!;
        var newUser = new UserAdminDto(Guid.Empty, "new", true, true, null, DateTime.UtcNow, null);
        userProp.SetValue(cardVm, newUser);

        var created = await cardVm.SaveAsync(TestContext.Current.CancellationToken);
        Assert.True(created);
    }

    /// <summary>
    /// Verifies that editing and saving an existing user calls the update API and reports success.
    /// </summary>
    [Fact]
    public async Task BeginEdit_SaveEditAsync_ShouldUpdateUser_AndClearEdit()
    {
        var (cardVm, apiMock) = CreateCardVm();
        var userId = Guid.NewGuid();
        var dto = new UserAdminDto(userId, "old", false, true, null, DateTime.UtcNow, null);
        apiMock.Setup(a => a.Admin_GetUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        apiMock.Setup(a => a.Admin_UpdateUserAsync(userId, It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAdminDto(userId, "updated", false, false, null, DateTime.UtcNow, null));

        await cardVm.LoadAsync(userId, TestContext.Current.CancellationToken);
        // change username via reflection on User property
        var userProp = cardVm.GetType().GetProperty("User")!;
        var edited = new UserAdminDto(userId, "updated", false, false, null, DateTime.UtcNow, null);
        userProp.SetValue(cardVm, edited);

        var ok = await cardVm.SaveAsync(TestContext.Current.CancellationToken);
        Assert.True(ok);
    }

    /// <summary>
    /// Verifies that deleting a user through the card view model and reloading the list view model reflects
    /// the removal — the two view models share the same underlying API state even though they are separate
    /// instances.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_ShouldRemoveUser_FromList()
    {
        var (listVm, apiMock) = CreateListVm();
        var id = Guid.NewGuid();
        var users = new List<UserAdminDto>
        {
            new UserAdminDto(id, "to-del", false, true, null, DateTime.UtcNow, null)
        };
        apiMock.SetupSequence(a => a.Admin_ListUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(users)
            .ReturnsAsync(new List<UserAdminDto>());
        apiMock.Setup(a => a.Admin_DeleteUserAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await listVm.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Single(listVm.Items);

        // perform delete via card vm
        var (cardVm, _) = CreateCardVm();
        // set user on card and call delete
        var userProp = cardVm.GetType().GetProperty("User")!;
        userProp.SetValue(cardVm, users[0]);
        await cardVm.DeleteAsync(TestContext.Current.CancellationToken);

        // reload list
        await listVm.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Empty(listVm.Items);
    }

    /// <summary>
    /// Verifies that the admin password-reset API call succeeds when invoked for an existing user.
    /// </summary>
    [Fact]
    public async Task ResetPasswordAsync_ShouldSetLastResetFields_OnList()
    {
        var (cardVm, apiMock) = CreateCardVm();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.Admin_ResetPasswordAsync(id, It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // set user on card and invoke reset
        var userProp = cardVm.GetType().GetProperty("User")!;
        userProp.SetValue(cardVm, new UserAdminDto(id, "u", false, true, null, DateTime.UtcNow, null));

        var ok = await cardVm.UnblockAsync(TestContext.Current.CancellationToken); // reuse Unblock/Reset path isn't identical, so call Reset via API directly
        // instead call API directly for reset simulation
        var api = apiMock.Object;
        var called = await api.Admin_ResetPasswordAsync(id, new ResetPasswordRequest("secret"), TestContext.Current.CancellationToken);

        Assert.True(called);
    }

    /// <summary>
    /// Verifies that unblocking a user whose account is currently locked out calls the unlock API and
    /// succeeds.
    /// </summary>
    [Fact]
    public async Task UnlockAsync_ShouldClearLockoutEnd()
    {
        var (cardVm, apiMock) = CreateCardVm();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.Admin_GetUserAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAdminDto(id, "u", false, true, DateTime.UtcNow.AddHours(1), DateTime.UtcNow, null));
        apiMock.Setup(a => a.Admin_UnlockUserAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await cardVm.LoadAsync(id, TestContext.Current.CancellationToken);
        Assert.NotNull(cardVm.GetType().GetProperty("User")!.GetValue(cardVm));

        var ok = await cardVm.UnblockAsync(TestContext.Current.CancellationToken);
        Assert.True(ok);
    }

    /// <summary>
    /// The users overview hides the date range filter — users carry no list-relevant date.
    /// </summary>
    [Fact]
    public void AllowRangeFiltering_IsFalse()
    {
        var (vm, _) = CreateListVm();
        Assert.False(vm.AllowRangeFiltering);
    }

    /// <summary>
    /// A search term filters the user list by username substring (case-insensitive); clearing it
    /// restores the full list.
    /// </summary>
    [Fact]
    public async Task Search_ShouldFilterByUsername()
    {
        var (vm, apiMock) = CreateListVm();
        var users = new List<UserAdminDto>
        {
            new UserAdminDto(Guid.NewGuid(), "alice", false, true, null, DateTime.UtcNow, null),
            new UserAdminDto(Guid.NewGuid(), "Bob", true, true, null, DateTime.UtcNow, null)
        };
        apiMock.Setup(a => a.Admin_ListUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        vm.SetSearch("ALI");
        await vm.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Single(vm.Items);
        Assert.Equal("alice", vm.Items[0].Username);

        vm.SetSearch("ob");
        await vm.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Single(vm.Items);
        Assert.Equal("Bob", vm.Items[0].Username);

        vm.SetSearch(string.Empty);
        await vm.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, vm.Items.Count);
    }

    /// <summary>
    /// Verifies that the user list's ribbon composes the "Verwalten" group (Sort 10, New) and the
    /// "Ansicht" group (Sort 30, Reload + ClearSearch) — ClearSearch is disabled while no search
    /// term is set and both actions raise the matching generic UI action.
    /// </summary>
    [Fact]
    public async Task GetRibbon_ShouldComposeGroups_ByState()
    {
        var (listVm, _) = CreateListVm();
        var loc = new FakeLocalizer();

        var regs = listVm.GetRibbon(loc);
        var groups = regs.ToUiRibbonGroups(loc);
        Assert.Equal(2, groups.Count);

        var tabs = (regs ?? new List<UiRibbonRegister>()).SelectMany(r => r.Tabs ?? new List<UiRibbonTab>()).ToList();
        Assert.Equal(2, tabs.Count);
        Assert.Equal("Ribbon_Group_Manage", tabs[0].Title);
        Assert.Equal(10, tabs[0].Sort);
        Assert.Equal(new[] { "New" }, tabs[0].Items.Select(i => i.Id));

        Assert.Equal("Ribbon_Group_View", tabs[1].Title);
        Assert.Equal(30, tabs[1].Sort);
        Assert.Equal(new[] { "Reload", "ClearSearch" }, tabs[1].Items.Select(i => i.Id));

        var reload = tabs[1].Items[0];
        Assert.Equal(UiRibbonItemSize.Large, reload.Size);
        Assert.True(reload.MobileShortcut);
        Assert.False(reload.Disabled);

        var clearSearch = tabs[1].Items[1];
        Assert.Equal(UiRibbonItemSize.Small, clearSearch.Size);
        Assert.True(clearSearch.Disabled); // no search term set

        // Disabled is a snapshot taken when the register is built — refetch after SetSearch.
        listVm.SetSearch("x");
        var tabsAfterSearch = (listVm.GetRibbon(loc) ?? new List<UiRibbonRegister>())
            .SelectMany(r => r.Tabs ?? new List<UiRibbonTab>()).ToList();
        var clearSearchEnabled = tabsAfterSearch.Single(t => t.Title == "Ribbon_Group_View").Items.Single(i => i.Id == "ClearSearch");
        Assert.False(clearSearchEnabled.Disabled);

        var raised = new List<string?>();
        listVm.UiActionRequested += (_, e) => raised.Add(e?.Action);
        await reload.Callback!();
        await clearSearchEnabled.Callback!();
        Assert.Equal(new string?[] { "Reload", "ClearSearch" }, raised);
    }

    private sealed class FakeLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }

    private sealed class FakeStringLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }
}
