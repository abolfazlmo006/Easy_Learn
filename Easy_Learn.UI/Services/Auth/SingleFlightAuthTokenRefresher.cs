using System.Collections.Concurrent;

namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// Single-flight wrapper around the refresh call. A burst of 401s (parallel API calls
/// on one page, or two requests of the same session) would otherwise rotate the same
/// refresh token several times; the API treats the second rotation as reuse and revokes
/// the whole family. Callers presenting the same token therefore await one shared
/// <see cref="Task{TResult}"/>, and the finished result is cached for a short while so a
/// late 401 cannot start a second rotation with an already consumed token.
/// </summary>
public sealed class SingleFlightAuthTokenRefresher : IAuthTokenRefresher, IDisposable
{
    /// <summary>How long a completed refresh stays cached for late 401s of the same token.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromMinutes(5);

    private sealed class Entry
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public Task<RefreshedTokens?>? Refresh { get; set; }
        public DateTimeOffset CompletedAt { get; set; }
    }

    private readonly IAuthTokenRefresher _inner;
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public SingleFlightAuthTokenRefresher(IAuthTokenRefresher inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public async Task<RefreshedTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        RemoveExpiredEntries();
        var entry = _entries.GetOrAdd(refreshToken, _ => new Entry());

        Task<RefreshedTokens?> refresh;
        await entry.Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (entry.Refresh is null)
            {
                // Not tied to one caller's token: the shared call must finish for the
                // other waiters even if the request that started it is aborted.
                entry.Refresh = RunAsync(refreshToken, entry);
            }

            refresh = entry.Refresh;
        }
        finally
        {
            entry.Gate.Release();
        }

        return await refresh.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<RefreshedTokens?> RunAsync(string refreshToken, Entry entry)
    {
        try
        {
            return await _inner.RefreshAsync(refreshToken, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            entry.CompletedAt = DateTimeOffset.UtcNow;
        }
    }

    private void RemoveExpiredEntries()
    {
        var cutoff = DateTimeOffset.UtcNow - Retention;
        foreach (var pair in _entries)
        {
            if (pair.Value.CompletedAt != default && pair.Value.CompletedAt < cutoff)
            {
                _entries.TryRemove(pair);
            }
        }
    }

    public void Dispose()
    {
        foreach (var entry in _entries.Values)
        {
            entry.Gate.Dispose();
        }

        _entries.Clear();
    }
}
