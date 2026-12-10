using System.Net.Http.Headers;

namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// Attaches the API access token to every outgoing request of the typed NSwag
/// client. The token lives server-side in the session (<see cref="ITokenStore"/>),
/// so callers no longer mutate <c>HttpClient.DefaultRequestHeaders</c> by hand.
/// </summary>
public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly ITokenStore _tokenStore;

    public BearerTokenHandler(ITokenStore tokenStore)
    {
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = _tokenStore.Get();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
