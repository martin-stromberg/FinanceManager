using System.Globalization;
using System.Threading.RateLimiting;
using FinanceManager.Shared.Dtos.Common;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Rate-limiting policy for the anonymous login endpoint, partitioned by client IP address.
/// </summary>
public sealed class AuthLoginRateLimiterPolicy : IRateLimiterPolicy<string>
{
    private const string PermitLimitKey = "RateLimiting:AuthLogin:PermitLimit";
    private const string WindowSecondsKey = "RateLimiting:AuthLogin:WindowSeconds";
    private const string UnknownPartitionKey = "unknown";
    private const string Origin = "API_Auth";
    private const string ErrorCode = "Err_LoginRateLimited";
    private const string MessageResourceKey = "API_Auth_Err_LoginRateLimited";
    private const string FallbackMessage = "Too many sign-in attempts. Please try again later.";
    private const int DefaultPermitLimit = 30;
    private const int DefaultWindowSeconds = 30;

    private readonly int _permitLimit;
    private readonly int _windowSeconds;
    private readonly IStringLocalizer<Controllers.Controller> _localizer;

    /// <summary>
    /// Creates the login rate-limiting policy and validates its positive integer configuration values.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="localizer">The controller localizer used for the rejection message.</param>
    /// <exception cref="InvalidOperationException">Thrown when a configured limit value is invalid.</exception>
    public AuthLoginRateLimiterPolicy(IConfiguration configuration, IStringLocalizer<Controllers.Controller> localizer)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _permitLimit = ReadPositiveInt32(configuration, PermitLimitKey, DefaultPermitLimit);
        _windowSeconds = ReadPositiveInt32(configuration, WindowSecondsKey, DefaultWindowSeconds);
    }

    /// <inheritdoc />
    public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected => OnRejectedAsync;

    /// <inheritdoc />
    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownPartitionKey;
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = _permitLimit,
                Window = TimeSpan.FromSeconds(_windowSeconds),
                QueueLimit = 0
            });
    }

    private static int ReadPositiveInt32(IConfiguration configuration, string key, int defaultValue)
    {
        var rawValue = configuration[key];
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return defaultValue;
        }

        if (!int.TryParse(rawValue, out var value) || value <= 0)
        {
            throw new InvalidOperationException($"Configuration value '{key}' must be a positive integer.");
        }

        return value;
    }

    private async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.ContentType = "application/json; charset=utf-8";

        var language = SupportedAcceptLanguageResolver.Resolve(context.HttpContext.Request.Headers["Accept-Language"].ToString());
        var payload = ApiErrorDto.Create(Origin, ErrorCode, ResolveMessage(language));
        await response.WriteAsJsonAsync(payload, cancellationToken);
    }

    private string ResolveMessage(string language)
    {
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(language);
            var localized = _localizer[MessageResourceKey];
            return localized.ResourceNotFound ? FallbackMessage : localized.Value;
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
