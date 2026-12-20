using System.Collections.Concurrent;
using System.Security.Claims;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Lightweight cart item count badge service for the site header.
    /// Caches the item count per user for 60 seconds so the header does not
    /// query the order API on every page request. Failures silently return 0.
    /// </summary>
    public interface ICartBadgeService
    {
        Task<int> GetItemCountAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
        void Invalidate(ClaimsPrincipal user);
    }

    public class CartBadgeService : ICartBadgeService
    {
        private readonly IClient _client;
        private readonly ILogger<CartBadgeService> _logger;
        private readonly ITokenStore _tokenStore;
        private static readonly ConcurrentDictionary<string, (int Count, DateTime At)> _cache = new();
        private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

        public CartBadgeService(IClient client, ILogger<CartBadgeService> logger, ITokenStore tokenStore)
        {
            _client = client;
            _logger = logger;
            _tokenStore = tokenStore;
        }

        public async Task<int> GetItemCountAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return 0;

            if (_cache.TryGetValue(userId, out var entry) && DateTime.UtcNow - entry.At < CacheTtl)
                return entry.Count;

            try
            {
                var token = _tokenStore.Get();
                if (string.IsNullOrEmpty(token))
                    return 0;

                var order = await _client.GetOrderAsync(cancellationToken);
                var count = order?.CourseListDtos?.Count ?? 0;

                _cache[userId] = (count, DateTime.UtcNow);
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cart badge fetch failed for user {UserId}", userId);
                return 0;
            }
        }

        public void Invalidate(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                _cache.TryRemove(userId, out _);
            }
        }
    }
}
