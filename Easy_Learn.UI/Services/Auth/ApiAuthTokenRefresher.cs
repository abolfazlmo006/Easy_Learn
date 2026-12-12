using System.Net.Http.Json;
using System.Text.Json;

namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// Calls the API's anonymous refresh endpoint on a dedicated client: the call must
/// not pass through <see cref="BearerTokenHandler"/>, which is the component asking for
/// the refresh in the first place. It is registered as a singleton and creates a
/// factory-managed client per call, so it can be wrapped by the process-wide
/// <see cref="SingleFlightAuthTokenRefresher"/> safely.
/// </summary>
public sealed class ApiAuthTokenRefresher : IAuthTokenRefresher
{
    /// <summary>Name of the named <see cref="HttpClient"/> registered in Program.cs.</summary>
    public const string HttpClientName = "AuthRefresh";

    private const string RefreshPath = "api/Authentication/Refresh";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;

    public ApiAuthTokenRefresher(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<RefreshedTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, RefreshPath)
        {
            Content = JsonContent.Create(new RefreshRequest { RefreshToken = refreshToken }, options: JsonOptions)
        };

        var client = _httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content
            .ReadFromJsonAsync<RefreshResponse>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        if (body is null || !body.SuccessFul || string.IsNullOrEmpty(body.Data) || string.IsNullOrEmpty(body.RefreshToken))
        {
            return null;
        }

        return new RefreshedTokens(body.Data, body.RefreshToken);
    }

    private sealed class RefreshRequest
    {
        public string RefreshToken { get; set; } = null!;
    }

    private sealed class RefreshResponse
    {
        public bool SuccessFul { get; set; }
        public string? Data { get; set; }
        public string? RefreshToken { get; set; }
    }
}
