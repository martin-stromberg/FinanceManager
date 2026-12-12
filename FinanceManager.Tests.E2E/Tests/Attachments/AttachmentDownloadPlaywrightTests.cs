using FinanceManager.Domain.Attachments;
using FinanceManager.Shared.Dtos.Attachments;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end coverage for the authenticated owner download of a user attachment from the attachments
/// overlay: the visible download link serves the file over the shared <c>api/attachments/{id}/download</c>
/// path using the browser auth cookie - no download token involved.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class AttachmentDownloadPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentDownloadPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture.</param>
    public AttachmentDownloadPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Happy path: the authenticated owner uploads a file, opens the attachments overlay of the contact
    /// card and clicks the visible download link. The browser downloads the file with the expected name
    /// and content.
    /// </summary>
    [Fact]
    public async Task AuthenticatedOwner_DownloadsAttachment_FromAttachmentsPanel()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var attachment = await OpenAttachmentOverlayAsync(page, "download");

        var downloadLink = attachment.Row.Locator("a.icon-btn").First;
        var download = await page.RunAndWaitForDownloadAsync(() => downloadLink.ClickAsync());

        Assert.Equal(attachment.FileName, download.SuggestedFilename);
        var path = await download.PathAsync();
        var downloaded = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(attachment.Content, downloaded);
    }

    /// <summary>
    /// Layout regression: the visible overlay content (the scrollable attachments table container) must
    /// stay fully contained in the dialog bounds; the table itself may scroll horizontally inside it.
    /// </summary>
    [Fact]
    public async Task AttachmentsOverlay_Content_StaysWithinDialogBounds()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var attachment = await OpenAttachmentOverlayAsync(page, "overlay");

        var dialogBox = await attachment.OverlayDialog.BoundingBoxAsync();
        var contentBox = await attachment.OverlayDialog.Locator(".table-responsive").BoundingBoxAsync();
        Assert.NotNull(dialogBox);
        Assert.NotNull(contentBox);
        Assert.True(contentBox!.X >= dialogBox!.X - 1, $"content X {contentBox.X} < dialog X {dialogBox.X}");
        Assert.True(contentBox.Y >= dialogBox.Y - 1, $"content Y {contentBox.Y} < dialog Y {dialogBox.Y}");
        Assert.True(contentBox.X + contentBox.Width <= dialogBox.X + dialogBox.Width + 1, "content right edge exceeds dialog");
        Assert.True(contentBox.Y + contentBox.Height <= dialogBox.Y + dialogBox.Height + 1, "content bottom edge exceeds dialog");
    }

    private async Task<AttachmentOverlayTestData> OpenAttachmentOverlayAsync(IPage page, string testPurpose)
    {
        var username = $"attachment-{testPurpose}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        var user = await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);

        var seed = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var contactId = await seed.CreateBankContactAsync($"Download Contact {Guid.NewGuid():N}");

        var fileName = $"{testPurpose}-{Guid.NewGuid():N}.txt";
        var content = $"attachment-content-{Guid.NewGuid():N}";
        var uploadPath = $"/api/attachments/{(short)AttachmentEntityKind.Contact}/{contactId}";
        await BrowserApiHelper.PostMultipartAsync<AttachmentDto>(page, uploadPath, fileName, "text/plain", Encoding.UTF8.GetBytes(content));

        await page.GotoAsync($"/card/contacts/{contactId}");
        await page.Locator(".card-view").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        await page.Locator("#Attachments").ClickAsync();
        var overlayDialog = page.Locator(".split-dialog:not(.confirm-dialog)");
        await overlayDialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        var row = overlayDialog.Locator("tbody tr", new() { HasText = fileName });
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        return new AttachmentOverlayTestData(fileName, content, overlayDialog, row);
    }

    private sealed record AttachmentOverlayTestData(string FileName, string Content, ILocator OverlayDialog, ILocator Row);
}
