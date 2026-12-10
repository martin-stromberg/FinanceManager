using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinanceManager.Application.Users;
using FinanceManager.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Integration coverage for the anonymous authentication rate-limiting policies.
/// </summary>
public sealed class AuthRateLimitingTests
{
    private const string ValidPassword = "Secret123";
    private const string LoginPath = "/api/auth/login";

    private static TestWebApplicationFactory CreateLimitedFactory()
    {
        var factory = new TestWebApplicationFactory();
        factory.ConfigurationOverrides["RateLimiting:AuthSensitive:PermitLimit"] = "2";
        factory.ConfigurationOverrides["RateLimiting:AuthSensitive:WindowSeconds"] = "300";
        return factory;
    }

    private static TestWebApplicationFactory CreateLoginLimitedFactory(int permitLimit, int windowSeconds)
    {
        var factory = new TestWebApplicationFactory();
        factory.ConfigurationOverrides["RateLimiting:AuthLogin:PermitLimit"] = permitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture);
        factory.ConfigurationOverrides["RateLimiting:AuthLogin:WindowSeconds"] = windowSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return factory;
    }

    /// <summary>The anonymous user-existence probe returns 429 once the permit limit is exhausted.</summary>
    [Fact]
    public async Task UsersExists_RateLimited_Returns429()
    {
        using var factory = CreateLimitedFactory();
        using var client = factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            using var response = await client.GetAsync("/api/users/exists", TestContext.Current.CancellationToken);
            statuses.Add(response.StatusCode);
        }

        Assert.Contains(HttpStatusCode.OK, statuses);
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }

    /// <summary>The anonymous registration endpoint returns 429 once the permit limit is exhausted.</summary>
    [Fact]
    public async Task Register_RateLimited_Returns429()
    {
        using var factory = CreateLimitedFactory();
        using var client = factory.CreateClient();

        HttpStatusCode last = HttpStatusCode.OK;
        for (var i = 0; i < 4; i++)
        {
            var content = new StringContent(
                $"{{\"username\":\"u{i}_{Guid.NewGuid():N}\",\"password\":\"Secret123\"}}",
                System.Text.Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync("/api/auth/register", content, TestContext.Current.CancellationToken);
            last = response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    /// <summary>A login request above the limit returns the standardized localized API error contract.</summary>
    [Fact]
    public async Task Login_RateLimited_Returns429WithApiErrorBody()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var client = factory.CreateClient();
        const string remoteIp = "192.0.2.20";

        using var first = await SendLoginAsync(client, remoteIp: remoteIp);
        using var limited = await SendLoginAsync(client, remoteIp: remoteIp);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        using var body = await ReadJsonAsync(limited);
        Assert.Equal("API_Auth", body.RootElement.GetProperty("origin").GetString());
        Assert.Equal("Err_LoginRateLimited", body.RootElement.GetProperty("code").GetString());
        Assert.Equal("Err_LoginRateLimited", body.RootElement.GetProperty("error").GetString());
        var message = body.RootElement.GetProperty("message").GetString();
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.DoesNotContain("192.0.2.20", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("permit", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("lockout", message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Successful, failed and model-invalid login requests each consume login permits.</summary>
    [Fact]
    public async Task Login_RateLimited_CountsSuccessFailureAndInvalidModel()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 3, windowSeconds: 300);
        using var client = factory.CreateClient();
        const string remoteIp = "192.0.2.21";

        using var success = await SendLoginAsync(client, TestWebApplicationFactory.BootstrapAdminUsername, TestWebApplicationFactory.BootstrapAdminPassword, remoteIp);
        using var failure = await SendLoginAsync(client, TestWebApplicationFactory.BootstrapAdminUsername, "Wrong123", remoteIp);
        using var invalidModel = await SendLoginAsync(client, username: "ab", password: "123", remoteIp: remoteIp);
        using var limited = await SendLoginAsync(client, remoteIp: remoteIp);

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, failure.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidModel.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    /// <summary>A rate-limited login request is rejected before the authentication service is invoked.</summary>
    [Fact]
    public async Task Login_RateLimited_DoesNotInvokeUserAuthService()
    {
        var countingAuth = new CountingUserAuthService();
        using var baseFactory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserAuthService>();
                services.AddSingleton<IUserAuthService>(countingAuth);
            });
        });
        using var client = factory.CreateClient();
        const string remoteIp = "192.0.2.22";

        using var first = await SendLoginAsync(client, remoteIp: remoteIp);
        using var limited = await SendLoginAsync(client, remoteIp: remoteIp);

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(1, countingAuth.LoginCallCount);
    }

    /// <summary>The login quota is independent from the auth-sensitive registration and existence-probe quota.</summary>
    [Fact]
    public async Task Login_RateLimit_IsIndependentFromAuthSensitive()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var client = factory.CreateClient();
        const string remoteIp = "192.0.2.23";

        using var first = await SendLoginAsync(client, remoteIp: remoteIp);
        using var limited = await SendLoginAsync(client, remoteIp: remoteIp);
        using var exists = await SendWithRemoteIpAsync(client, HttpMethod.Get, "/api/users/exists", remoteIp);
        using var register = await SendWithRemoteIpAsync(
            client,
            HttpMethod.Post,
            "/api/auth/register",
            remoteIp,
            JsonContent.Create(new
            {
                username = $"independent-{Guid.NewGuid():N}",
                password = ValidPassword
            }));

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(HttpStatusCode.OK, exists.StatusCode);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
    }

    /// <summary>Login permits are partitioned independently per remote IP address.</summary>
    [Fact]
    public async Task Login_RateLimit_IsPartitionedPerRemoteIp()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var client = factory.CreateClient();

        using var first = await SendLoginAsync(client, remoteIp: "192.0.2.24");
        using var limited = await SendLoginAsync(client, remoteIp: "192.0.2.24");
        using var otherPartition = await SendLoginAsync(client, remoteIp: "192.0.2.25");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherPartition.StatusCode);
    }

    /// <summary>A trusted forwarded client IP determines the login rate-limit partition.</summary>
    [Fact]
    public async Task Login_RateLimit_UsesTrustedForwardedClientIp()
    {
        const string proxyIp = "192.0.2.30";
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        factory.ConfigurationOverrides["ReverseProxy:KnownProxies"] = proxyIp;
        using var client = factory.CreateClient();

        using var first = await SendLoginAsync(client, remoteIp: proxyIp, forwardedFor: "198.51.100.10");
        using var limited = await SendLoginAsync(client, remoteIp: proxyIp, forwardedFor: "198.51.100.10");
        using var otherClient = await SendLoginAsync(client, remoteIp: proxyIp, forwardedFor: "198.51.100.11");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherClient.StatusCode);
    }

    /// <summary>Forwarded headers from an untrusted peer cannot rotate the login rate-limit partition.</summary>
    [Fact]
    public async Task Login_RateLimit_IgnoresForwardedForFromUntrustedPeer()
    {
        const string proxyIp = "192.0.2.31";
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var client = factory.CreateClient();

        using var first = await SendLoginAsync(client, remoteIp: proxyIp, forwardedFor: "198.51.100.20");
        using var spoofed = await SendLoginAsync(client, remoteIp: proxyIp, forwardedFor: "198.51.100.21");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, spoofed.StatusCode);
    }

    /// <summary>The server-side 429 message follows the first supported Accept-Language value.</summary>
    [Fact]
    public async Task Login_RateLimited_UsesAcceptLanguageForApiErrorMessage()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 300);
        using var client = factory.CreateClient();

        using var germanFirst = await SendLoginAsync(client, remoteIp: "192.0.2.40");
        using var germanLimited = await SendLoginAsync(client, remoteIp: "192.0.2.40", acceptLanguage: "de");
        using var englishFirst = await SendLoginAsync(client, remoteIp: "192.0.2.41");
        using var englishLimited = await SendLoginAsync(client, remoteIp: "192.0.2.41", acceptLanguage: "en");

        using var germanBody = await ReadJsonAsync(germanLimited);
        using var englishBody = await ReadJsonAsync(englishLimited);
        Assert.Equal("Zu viele Anmeldeversuche. Bitte versuchen Sie es später erneut.", germanBody.RootElement.GetProperty("message").GetString());
        Assert.Equal("Too many sign-in attempts. Please try again later.", englishBody.RootElement.GetProperty("message").GetString());
    }

    /// <summary>The fixed login window replenishes after its configured duration.</summary>
    [Fact]
    public async Task Login_RateLimit_ReplenishesAfterWindow()
    {
        using var factory = CreateLoginLimitedFactory(permitLimit: 1, windowSeconds: 2);
        using var client = factory.CreateClient();
        const string remoteIp = "192.0.2.50";

        using var first = await SendLoginAsync(client, remoteIp: remoteIp);
        using var limited = await SendLoginAsync(client, remoteIp: remoteIp);
        await Task.Delay(TimeSpan.FromMilliseconds(2500), TestContext.Current.CancellationToken);
        using var replenished = await SendLoginAsync(client, remoteIp: remoteIp);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, replenished.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendWithRemoteIpAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string remoteIp,
        HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = content
        };
        request.Headers.TryAddWithoutValidation(RemoteIpTestStartupFilter.RemoteIpHeader, remoteIp);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<HttpResponseMessage> SendLoginAsync(
        HttpClient client,
        string username = "missing.user",
        string password = "Wrong123",
        string? remoteIp = null,
        string? forwardedFor = null,
        string? acceptLanguage = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LoginPath)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { username, password }),
                System.Text.Encoding.UTF8,
                "application/json")
        };
        if (!string.IsNullOrWhiteSpace(remoteIp))
        {
            request.Headers.TryAddWithoutValidation(RemoteIpTestStartupFilter.RemoteIpHeader, remoteIp);
        }

        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        }

        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return JsonDocument.Parse(content);
    }

    private sealed class CountingUserAuthService : IUserAuthService
    {
        private int _loginCallCount;

        public int LoginCallCount => _loginCallCount;

        public Task<Result<AuthResult>> RegisterAsync(RegisterUserCommand command, CancellationToken ct)
            => Task.FromResult(Result<AuthResult>.Fail("Registration unavailable in this test."));

        public Task<Result<AuthResult>> LoginAsync(LoginCommand command, CancellationToken ct)
        {
            Interlocked.Increment(ref _loginCallCount);
            return Task.FromResult(Result<AuthResult>.Fail("Invalid credentials"));
        }

        public Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct)
            => Task.FromResult(Result.Fail("Password changes unavailable in this test."));
    }
}
