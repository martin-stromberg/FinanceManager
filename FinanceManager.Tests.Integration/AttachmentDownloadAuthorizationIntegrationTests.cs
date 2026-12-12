using System.Net;
using System.Net.Http.Headers;
using FinanceManager.Application.Attachments;
using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Integration tests for the authorization contract of <c>GET /api/attachments/{id}/download</c> and the
/// removed <c>POST /api/attachments/{id}/download-token</c> endpoint: anonymous access to user attachments
/// is rejected with 401 (with or without a legacy token query value), authenticated foreign access and
/// missing attachments are answered with a uniform 404, and only the authenticated owner receives the file.
/// </summary>
public sealed class AttachmentDownloadAuthorizationIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private const string JwtKey = "PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64";

    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentDownloadAuthorizationIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The shared web application factory.</param>
    public AttachmentDownloadAuthorizationIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// An anonymous request for an existing user attachment is rejected with 401 - the catalog
    /// short-circuit does not apply and no authenticated context exists.
    /// </summary>
    [Fact]
    public async Task Download_UserAttachment_Anonymous_Returns401()
    {
        var attachmentId = await UploadUrlAttachmentAsync(TestWebApplicationFactory.BootstrapAdminUsername);
        using var http = CreateAnonymousClient();

        using var response = await http.GetAsync($"/api/attachments/{attachmentId}/download", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// The authenticated owner receives the file with 200 and the exact uploaded content.
    /// </summary>
    [Fact]
    public async Task Download_UserAttachment_Owner_ReturnsFile()
    {
        var content = "owner-download-content"u8.ToArray();
        Guid attachmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var owner = db.Users.Single(u => u.UserName == TestWebApplicationFactory.BootstrapAdminUsername);
            var attachments = scope.ServiceProvider.GetRequiredService<IAttachmentService>();
            var dto = await attachments.UploadAsync(owner.Id, AttachmentEntityKind.Contact, Guid.NewGuid(), new MemoryStream(content), "owner.txt", "text/plain", null, TestContext.Current.CancellationToken);
            attachmentId = dto.Id;
        }
        using var http = await CreateBearerClientAsync(TestWebApplicationFactory.BootstrapAdminUsername);

        using var response = await http.GetAsync($"/api/attachments/{attachmentId}/download", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        body.Should().Equal(content);
    }

    /// <summary>
    /// An authenticated user who does not own the attachment receives a uniform 404 - no distinction
    /// between foreign, missing or deleted attachments.
    /// </summary>
    [Fact]
    public async Task Download_UserAttachment_AuthenticatedForeignUser_Returns404()
    {
        var attachmentId = await UploadUrlAttachmentAsync(TestWebApplicationFactory.BootstrapAdminUsername);
        var foreignUsername = $"foreign.{Guid.NewGuid():N}";
        await CreateTestUserAsync(foreignUsername);
        using var http = await CreateBearerClientAsync(foreignUsername);

        using var response = await http.GetAsync($"/api/attachments/{attachmentId}/download", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// An authenticated request for a non-existent attachment id is answered with 404.
    /// </summary>
    [Fact]
    public async Task Download_MissingAttachment_Authenticated_Returns404()
    {
        using var http = await CreateBearerClientAsync(TestWebApplicationFactory.BootstrapAdminUsername);

        using var response = await http.GetAsync($"/api/attachments/{Guid.NewGuid()}/download", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// A legacy <c>token</c> query value from the removed anonymous token download has no effect:
    /// anonymous non-catalog access still ends in 401.
    /// </summary>
    [Fact]
    public async Task Download_UserAttachment_AnonymousWithLegacyToken_Returns401()
    {
        var attachmentId = await UploadUrlAttachmentAsync(TestWebApplicationFactory.BootstrapAdminUsername);
        using var http = CreateAnonymousClient();

        using var response = await http.GetAsync($"/api/attachments/{attachmentId}/download?token=legacy-value", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// The removed <c>POST /api/attachments/{id}/download-token</c> endpoint no longer exists: routing
    /// finds no endpoint and answers 404 for anonymous and authenticated callers alike.
    /// </summary>
    [Fact]
    public async Task CreateDownloadToken_Endpoint_Returns404()
    {
        var attachmentId = Guid.NewGuid();
        using var anonymous = CreateAnonymousClient();
        using var authenticated = await CreateBearerClientAsync(TestWebApplicationFactory.BootstrapAdminUsername);

        using var anonymousResponse = await anonymous.PostAsync($"/api/attachments/{attachmentId}/download-token", null, TestContext.Current.CancellationToken);
        using var authenticatedResponse = await authenticated.PostAsync($"/api/attachments/{attachmentId}/download-token", null, TestContext.Current.CancellationToken);

        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        authenticatedResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private HttpClient CreateAnonymousClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
    }

    private async Task CreateTestUserAsync(string username)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var result = await userManager.CreateAsync(new User(username), "TestPw!23456");
        result.Succeeded.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    private async Task<HttpClient> CreateBearerClientAsync(string username)
    {
        bool isAdmin;
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = await userManager.FindByNameAsync(username);
            isAdmin = user != null && await userManager.IsInRoleAsync(user, "Admin");
        }
        var token = TestJwtTokens.Create(_factory.Services, JwtKey, username: username, includeAdminRole: isAdmin);
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<Guid> UploadUrlAttachmentAsync(string ownerUsername)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var owner = db.Users.Single(u => u.UserName == ownerUsername);
        var attachments = scope.ServiceProvider.GetRequiredService<IAttachmentService>();
        var dto = await attachments.CreateUrlAsync(owner.Id, AttachmentEntityKind.Contact, Guid.NewGuid(), "https://example.invalid/doc", "doc", null, TestContext.Current.CancellationToken);
        return dto.Id;
    }
}
