using FinanceManager.Application;
using FinanceManager.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers <c>SecurityCategoryCardViewModel</c>'s full CRUD lifecycle (load, create, update, delete,
/// including their respective failure paths surfacing <c>LastError</c>) and the ribbon's Save action being
/// disabled until the name field is actually edited.
/// </summary>
public sealed class SecurityCategoryDetailViewModelTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private static (FinanceManager.Web.ViewModels.Securities.Categories.SecurityCategoryCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        var sp = services.BuildServiceProvider();
        var vm = new FinanceManager.Web.ViewModels.Securities.Categories.SecurityCategoryCardViewModel(sp);
        return (vm, apiMock);
    }

    /// <summary>
    /// Verifies that loading an existing category by id populates the model's name and leaves no error set.
    /// </summary>
    [Fact]
    public async Task Initialize_Edit_Loads_Model()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var dto = new SecurityCategoryDto { Id = id, Name = "Cat1" };
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        await vm.InitializeAsync(id);

        Assert.Equal(id, vm.Id);
        Assert.Equal("Cat1", vm.Model.Name);
        Assert.Null(vm.LastError);
    }

    /// <summary>
    /// Verifies that loading a category id the API cannot find (returns <see langword="null"/>) sets a
    /// "Not found" error, so the user gets feedback instead of a silently empty card.
    /// </summary>
    [Fact]
    public async Task Initialize_Edit_NotFound_Sets_Error()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityCategoryDto?)null);

        await vm.InitializeAsync(id);

        Assert.Equal(id, vm.Id);
        Assert.Equal("Not found", vm.LastError);
    }

    /// <summary>
    /// Verifies that saving a new category (via a pending field edit applied to the card record) calls
    /// the create API with the entered name and reports success with no error.
    /// </summary>
    [Fact]
    public async Task Save_New_Success()
    {
        var (vm, apiMock) = CreateVm();
        var createdDto = new SecurityCategoryDto { Id = Guid.NewGuid(), Name = "NewCat" };
        apiMock.Setup(a => a.SecurityCategories_CreateAsync(It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);
        // ensure subsequent GET for the created id returns the created dto so LoadAsync does not set an error
        apiMock.Setup(a => a.SecurityCategories_GetAsync(createdDto.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);

        await vm.InitializeAsync(Guid.Empty);
        // set the card field text (and pending) so SaveAsync picks up the new name
        var nameField = vm.CardRecord?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        Assert.NotNull(nameField);
        vm.ValidateFieldValue(nameField!, "NewCat");
        // Apply pending values to the CardRecord so SaveAsync reads the updated field.Text
        vm.ApplyPendingValues(vm.CardRecord!);

        var ok = await vm.SaveAsync();

        Assert.True(ok);
        Assert.Null(vm.LastError);
        apiMock.Verify(a => a.SecurityCategories_CreateAsync(It.Is<SecurityCategoryRequest>(r => r.Name == "NewCat"), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that a failed create call (API returns <see langword="null"/>) reports failure and copies
    /// the API's <c>LastError</c> onto the view model so the failure reason reaches the user.
    /// </summary>
    [Fact]
    public async Task Save_New_Fail()
    {
        var (vm, apiMock) = CreateVm();
        apiMock.Setup(a => a.SecurityCategories_CreateAsync(It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityCategoryDto)null!);
        apiMock.SetupGet(a => a.LastError).Returns("bad");

        await vm.InitializeAsync(Guid.Empty);
        vm.Model.Name = "X";
        var ok = await vm.SaveAsync();

        Assert.False(ok);
        Assert.Equal("bad", vm.LastError);
    }

    /// <summary>
    /// Verifies that saving an edited existing category succeeds and clears any prior error.
    /// </summary>
    [Fact]
    public async Task Save_Edit_Success()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var existingDto = new SecurityCategoryDto { Id = id, Name = "Cat" };
        var updatedDto = new SecurityCategoryDto { Id = id, Name = "Updated" };

        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingDto);
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedDto);

        await vm.InitializeAsync(id);
        vm.Model.Name = "Updated";
        var ok = await vm.SaveAsync();

        Assert.True(ok);
        Assert.Null(vm.LastError);
    }

    /// <summary>
    /// Verifies that deleting a loaded category returns success when the API confirms the deletion.
    /// </summary>
    [Fact]
    public async Task Delete_Success()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var existingDto = new SecurityCategoryDto { Id = id, Name = "Cat" };

        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingDto);
        apiMock.Setup(a => a.SecurityCategories_DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await vm.InitializeAsync(id);
        var ok = await vm.DeleteAsync();

        Assert.True(ok);
    }

    /// <summary>
    /// Verifies that a failed deletion (API returns <see langword="false"/>) reports failure and copies
    /// the API's <c>LastError</c> onto the view model.
    /// </summary>
    [Fact]
    public async Task Delete_Fail()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var existingDto = new SecurityCategoryDto { Id = id, Name = "Cat" };

        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingDto);
        apiMock.Setup(a => a.SecurityCategories_DeleteAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        apiMock.SetupGet(a => a.LastError).Returns("oops");

        await vm.InitializeAsync(id);
        var ok = await vm.DeleteAsync();

        Assert.False(ok);
        Assert.Equal("oops", vm.LastError);
    }

    /// <summary>
    /// Verifies the ribbon's dirty-state gating for Save: a freshly initialized new-category card starts
    /// with Save disabled (no pending edits yet), and entering a name into the pending field flips Save to
    /// enabled - guarding against the user saving an unedited, effectively empty category.
    /// </summary>
    [Fact]
    public async Task Ribbon_Disables_Save_When_Name_Short()
    {
        var (vm, _) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();

        // initialize to ensure CardRecord is available
        await vm.InitializeAsync(Guid.Empty);

        var registers = vm.GetRibbon(loc)!;
        Assert.True(registers.Count == 1);

        var groups = registers.SelectMany(r => r.Tabs ?? new List<FinanceManager.Web.ViewModels.Common.UiRibbonTab>()).ToList();
        Assert.True(groups.Count == 2);

        var manage = groups.First(g => g.Title == "Ribbon_Group_Manage");
        var manageActions = manage.Items;
        var save = manageActions.First(i => i.Action == "Save");
        Assert.True(save.Disabled);

        // simulate editing the name via pending field to enable Save
        var nameField = vm.CardRecord?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        Assert.NotNull(nameField);
        vm.ValidateFieldValue(nameField!, "OK");

        registers = vm.GetRibbon(loc)!;
        groups = registers.SelectMany(r => r.Tabs ?? new List<FinanceManager.Web.ViewModels.Common.UiRibbonTab>()).ToList();
        manage = groups.First(g => g.Title == "Ribbon_Group_Manage");
        manageActions = manage.Items;
        save = manageActions.First(i => i.Action == "Save");
        Assert.False(save.Disabled);
    }

    /// <summary>
    /// The "Zurücksetzen" action must sit in the manage group directly behind Save as a small,
    /// disabled-by-default item with the undo icon and no mobile shortcut.
    /// </summary>
    [Fact]
    public async Task Ribbon_ContainsReset_AfterSave_InManageGroup()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        await vm.InitializeAsync(id);

        var manage = FindTab(vm, loc, "Ribbon_Group_Manage");
        var ids = manage.Items.Select(i => i.Id).ToList();
        var saveIndex = ids.IndexOf("Save");
        Assert.True(saveIndex >= 0);
        Assert.Equal(saveIndex + 1, ids.IndexOf("Reset"));

        var reset = manage.Items[saveIndex + 1];
        Assert.Equal(FinanceManager.Web.ViewModels.Common.UiRibbonItemSize.Small, reset.Size);
        Assert.Contains("#undo", reset.IconSvg);
        Assert.Equal("Ribbon_Reset", reset.Label);
        Assert.False(reset.MobileShortcut);
        Assert.True(reset.Disabled);
    }

    /// <summary>
    /// Reset discards the pending name edit and rebuilds the card record from the loaded
    /// model without re-fetching the category.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsPendingChanges()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        await vm.InitializeAsync(id);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        vm.ValidateFieldValue(nameField, "NewName");
        Assert.True(vm.HasPendingChanges);

        var reset = FindAction(vm, loc, "Reset");
        Assert.False(reset.Disabled);
        await reset.Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("Cat1", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name").Text);
        apiMock.Verify(a => a.SecurityCategories_GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// When the update call fails the save path must roll the model baseline back to the
    /// persisted state, so a subsequent Reset rebuilds the card from the persisted name -
    /// not from the unsaved value that had been copied into the model before the API call.
    /// </summary>
    [Fact]
    public async Task Reset_AfterFailedSave_RestoresPersistedBaseline()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityCategoryDto?)null);
        await vm.InitializeAsync(id);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        vm.ValidateFieldValue(nameField, "NewName");
        vm.ApplyPendingValues(vm.CardRecord!);

        var ok = await vm.SaveAsync();
        Assert.False(ok);
        Assert.Equal("Cat1", vm.Model.Name);

        await FindAction(vm, loc, "Reset").Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("Cat1", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name").Text);
    }

    /// <summary>
    /// When the update succeeds but the subsequent reload fails, the save must still report
    /// success and keep the just-persisted values as the reset baseline - it must not roll
    /// the model back to the pre-save state.
    /// </summary>
    [Fact]
    public async Task Save_Success_ReloadFailure_KeepsPersistedBaseline()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        apiMock.SetupSequence(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" })
            .ReturnsAsync((SecurityCategoryDto?)null);
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Updated" });
        await vm.InitializeAsync(id);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        vm.ValidateFieldValue(nameField, "Updated");
        vm.ApplyPendingValues(vm.CardRecord!);

        var ok = await vm.SaveAsync();

        Assert.True(ok);
        Assert.Equal("Updated", vm.Model.Name);
        Assert.False(vm.HasPendingChanges);
    }

    /// <summary>
    /// In new-create mode Reset must restore the initial state including the InitPrefill name
    /// without persisting anything.
    /// </summary>
    [Fact]
    public async Task Reset_NewMode_RestoresPrefill()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        vm.SetInitValue("PreCat");
        await vm.InitializeAsync(Guid.Empty);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        Assert.Equal("PreCat", nameField.Text);
        vm.ValidateFieldValue(nameField, "Other");
        Assert.True(vm.HasPendingChanges);

        await FindAction(vm, loc, "Reset").Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("PreCat", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name").Text);
        apiMock.Verify(a => a.SecurityCategories_CreateAsync(It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Selecting a symbol file uploads it immediately without assigning it, marks the symbol field
    /// as a pending change and enables the ribbon's Save action - the assignment must not happen
    /// eagerly on selection.
    /// </summary>
    [Fact]
    public async Task SymbolSelection_MarksPending_AndEnablesSave()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        var id = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttachmentDto(attachmentId, 11, id, "s.png", "image/png", 3, null, DateTime.UtcNow, false));

        await vm.InitializeAsync(id);
        var newId = await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");

        Assert.Equal(attachmentId, newId);
        Assert.True(vm.HasPendingChanges);
        Assert.Equal(attachmentId, Assert.IsType<Guid>(vm.PendingFieldValues["Card_Caption_SecurityCategory_Symbol"]));
        Assert.False(FindAction(vm, loc, "Save").Disabled);
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// When the symbol upload fails the view model reports the API error and does not mark any
    /// pending change, so Save stays disabled.
    /// </summary>
    [Fact]
    public async Task SymbolSelection_UploadFailure_SetsError()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttachmentDto)null!);
        apiMock.SetupGet(a => a.LastError).Returns("upload failed");

        await vm.InitializeAsync(id);
        var newId = await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");

        Assert.Null(newId);
        Assert.Equal("upload failed", vm.LastError);
        Assert.False(vm.HasPendingChanges);
    }

    /// <summary>
    /// Saving an existing category with a pending symbol assigns the uploaded attachment via the
    /// set-symbol API and refreshes the model's symbol id.
    /// </summary>
    [Fact]
    public async Task Save_Edit_AssignsPendingSymbol()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        apiMock.SetupSequence(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" })
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1", SymbolAttachmentId = attachmentId });
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttachmentDto(attachmentId, 11, id, "s.png", "image/png", 3, null, DateTime.UtcNow, false));
        apiMock.Setup(a => a.SecurityCategories_SetSymbolAsync(id, attachmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await vm.InitializeAsync(id);
        await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");
        var ok = await vm.SaveAsync();

        Assert.True(ok);
        Assert.Null(vm.LastError);
        Assert.Equal(attachmentId, vm.Model.SymbolAttachmentId);
        Assert.False(vm.HasPendingChanges);
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(id, attachmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// For a newly created category the pending symbol must be assigned with the freshly created
    /// category id - not with <see cref="Guid.Empty"/> - after the create call succeeded.
    /// </summary>
    [Fact]
    public async Task Save_New_AssignsSymbol_AfterCreate()
    {
        var (vm, apiMock) = CreateVm();
        var createdId = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        var createdDto = new SecurityCategoryDto { Id = createdId, Name = "NewCat", SymbolAttachmentId = attachmentId };
        apiMock.Setup(a => a.SecurityCategories_CreateAsync(It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);
        apiMock.Setup(a => a.SecurityCategories_GetAsync(createdId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdDto);
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttachmentDto(attachmentId, 11, Guid.Empty, "s.png", "image/png", 3, null, DateTime.UtcNow, false));
        apiMock.Setup(a => a.SecurityCategories_SetSymbolAsync(createdId, attachmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await vm.InitializeAsync(Guid.Empty);
        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        vm.ValidateFieldValue(nameField, "NewCat");
        await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");
        vm.ApplyPendingValues(vm.CardRecord!);

        var ok = await vm.SaveAsync();

        Assert.True(ok);
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(createdId, attachmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// When the set-symbol call fails after a successful update, the save reports the error and
    /// keeps the pending symbol value so the user can retry - the persisted name is not rolled back.
    /// </summary>
    [Fact]
    public async Task Save_SymbolAssignFailure_ReportsError_AndKeepsPending()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttachmentDto(attachmentId, 11, id, "s.png", "image/png", 3, null, DateTime.UtcNow, false));
        apiMock.Setup(a => a.SecurityCategories_SetSymbolAsync(id, attachmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        apiMock.SetupGet(a => a.LastError).Returns("assign failed");

        await vm.InitializeAsync(id);
        await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");
        var ok = await vm.SaveAsync();

        Assert.False(ok);
        Assert.Equal("assign failed", vm.LastError);
        Assert.True(vm.HasPendingChanges);
        Assert.Equal("Cat1", vm.Model.Name);
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(id, attachmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Reset must discard a pending symbol selection: the pending entry is cleared and a later
    /// save does not call the set-symbol API.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsPendingSymbol()
    {
        var (vm, apiMock) = CreateVm();
        var loc = new TestLocalizer<SecurityCategoryDetailViewModelTests>();
        var id = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.Attachments_UploadFileAsync(It.IsAny<short>(), It.IsAny<Guid>(), It.IsAny<System.IO.Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<short?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AttachmentDto(attachmentId, 11, id, "s.png", "image/png", 3, null, DateTime.UtcNow, false));

        await vm.InitializeAsync(id);
        await vm.ValidateSymbolAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "s.png", "image/png");
        Assert.True(vm.HasPendingChanges);

        await FindAction(vm, loc, "Reset").Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Null(vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Symbol").SymbolId);

        await vm.SaveAsync();
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// A pure name change without a symbol selection must not trigger the set-symbol API - name and
    /// symbol remain independently saveable.
    /// </summary>
    [Fact]
    public async Task Save_WithoutSymbolSelection_DoesNotCallSetSymbol()
    {
        var (vm, apiMock) = CreateVm();
        var id = Guid.NewGuid();
        apiMock.Setup(a => a.SecurityCategories_GetAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Cat1" });
        apiMock.Setup(a => a.SecurityCategories_UpdateAsync(id, It.IsAny<SecurityCategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityCategoryDto { Id = id, Name = "Updated" });

        await vm.InitializeAsync(id);
        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SecurityCategory_Name");
        vm.ValidateFieldValue(nameField, "Updated");
        vm.ApplyPendingValues(vm.CardRecord!);

        var ok = await vm.SaveAsync();

        Assert.True(ok);
        apiMock.Verify(a => a.SecurityCategories_SetSymbolAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static FinanceManager.Web.ViewModels.Common.UiRibbonTab FindTab(FinanceManager.Web.ViewModels.Securities.Categories.SecurityCategoryCardViewModel vm, IStringLocalizer loc, string title)
        => vm.GetRibbonRegisters(loc)!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<FinanceManager.Web.ViewModels.Common.UiRibbonTab>())
            .Single(t => t.Title == title);

    private static FinanceManager.Web.ViewModels.Common.UiRibbonAction FindAction(FinanceManager.Web.ViewModels.Securities.Categories.SecurityCategoryCardViewModel vm, IStringLocalizer loc, string actionId)
        => vm.GetRibbonRegisters(loc)!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<FinanceManager.Web.ViewModels.Common.UiRibbonTab>())
            .SelectMany(t => t.Items)
            .Single(a => a.Id == actionId);

    private sealed class TestLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }
}
