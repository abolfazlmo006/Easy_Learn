using System.Net;
using System.Net.Http.Headers;

namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// Attaches the API access token to every outgoing request of the typed NSwag
/// client. The tokens live server-side in the session (<see cref="ITokenStore"/>),
/// so callers no longer mutate <c>HttpClient.DefaultRequestHeaders</c> by hand.
/// On a single 401 it refreshes the pair once, updates the session and retries the
/// request once; if the refresh fails it clears the session and signals re-login.
/// </summary>
public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly ITokenStore _tokenStore;
    private readonly IAuthTokenRefresher _tokenRefresher;

    public BearerTokenHandler(ITokenStore tokenStore, IAuthTokenRefresher tokenRefresher)
    {
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _tokenRefresher = tokenRefresher ?? throw new ArgumentNullException(nameof(tokenRefresher));
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sentToken = _tokenStore.Get();
        Attach(request, sentToken);

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.Unauthorized || string.IsNullOrEmpty(sentToken))
        {
            return response;
        }

        // Another in-flight request may have refreshed the session while this one was
        // waiting for its 401. Retrying with the new token avoids a second rotation,
        // which the API would treat as reuse and punish by killing the family.
        var currentToken = _tokenStore.Get();
        if (!string.IsNullOrEmpty(currentToken) && currentToken != sentToken)
        {
            response.Dispose();
            return await RetryOnceAsync(request, currentToken, cancellationToken).ConfigureAwait(false);
        }

        var refreshToken = _tokenStore.GetRefreshToken();
        if (string.IsNullOrEmpty(refreshToken))
        {
            response.Dispose();
            _tokenStore.Clear();
            throw new SessionExpiredException();
        }

        var refreshed = await _tokenRefresher
            .RefreshAsync(refreshToken, cancellationToken)
            .ConfigureAwait(false);

        if (refreshed is null)
        {
            response.Dispose();
            _tokenStore.Clear();
            throw new SessionExpiredException();
        }

        _tokenStore.Set(refreshed.AccessToken);
        _tokenStore.SetRefreshToken(refreshed.RefreshToken);

        response.Dispose();
        return await RetryOnceAsync(request, refreshed.AccessToken, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Resends the request once with a fresh token. A second 401 means the session is
    /// gone: clear it and ask the middleware to sign the cookie out and redirect to
    /// login, exactly once (the retry never re-enters this handler, so there is no loop).
    /// </summary>
    private async Task<HttpResponseMessage> RetryOnceAsync(
        HttpRequestMessage request,
        string accessToken,
        CancellationToken cancellationToken)
    {
        var retried = await ResendAsync(request, accessToken, cancellationToken).ConfigureAwait(false);
        if (retried.StatusCode == HttpStatusCode.Unauthorized)
        {
            retried.Dispose();
            _tokenStore.Clear();
            throw new SessionExpiredException();
        }

        return retried;
    }

    private async Task<HttpResponseMessage> ResendAsync(
        HttpRequestMessage request,
        string accessToken,
        CancellationToken cancellationToken)
    {
        // HttpRequestMessage is single-use, so the retry is a copy sent straight to the
        // inner handler: it can never re-enter this handler, so there is no retry loop.
        using var retry = await CloneAsync(request, cancellationToken).ConfigureAwait(false);
        Attach(retry, accessToken);
        return await base.SendAsync(retry, cancellationToken).ConfigureAwait(false);
    }

    private static void Attach(HttpRequestMessage request, string? token)
    {
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    private static async Task<HttpRequestMessage> CloneAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (request.Content is not null)
        {
            var body = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            var content = new ByteArrayContent(body);
            foreach (var header in request.Content.Headers)
            {
                content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            clone.Content = content;
        }

        foreach (var option in request.Options)
        {
            clone.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);
        }

        return clone;
    }
}
