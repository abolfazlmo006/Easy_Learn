using System.Net.Http.Headers;

namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// Attaches the API access token to every outgoing request of the typed NSwag client.
/// The token lives in the encrypted authentication cookie (<see cref="ITokenStore"/>),
/// so callers never mutate <c>HttpClient.DefaultRequestHeaders</c> by hand.
/// An expired token simply reaches the API as a 401; the error middleware then signs
/// the user out and redirects to the login page.
/// </summary>
public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly ITokenStore _tokenStore;

    public BearerTokenHandler(ITokenStore tokenStore)
    {
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = _tokenStore.Get();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
