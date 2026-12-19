namespace FinanceManager.Web.Infrastructure.Auth;

/// <summary>
/// Result payload returned by the browser-side authentication JavaScript helpers
/// (<c>fmAuthLogin</c>, <c>fmAuthChangePassword</c>) used by the login and change-password pages.
/// </summary>
internal sealed class AuthJsResult
{
    /// <summary>Indicates whether the authentication request succeeded.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("ok")]
    public bool Ok { get; set; }

    /// <summary>HTTP status code observed by the browser for the request.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public int Status { get; set; }

    /// <summary>Optional machine-readable error code returned by the API.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>Optional human-readable error message returned by the API.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("error")]
    public string? Error { get; set; }
}
