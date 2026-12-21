using System.Collections.Concurrent;
using System.Security.Claims;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Lightweight notification badge service for the site header.
    /// Caches the unread count per user for 60 seconds so the header
    /// does not hit the notification API on every single request.
    /// On any API failure it silently returns 0 so the site never breaks.
    /// </summary>
    public interface INotificationBadgeService
    {
        Task<int> GetUnreadCountAsync(ClaimsPrincipal user);
        void Invalidate(ClaimsPrincipal user);
    }

    public class NotificationBadgeService : INotificationBadgeService
    {
        private readonly IClient _client;
        private readonly ILogger<NotificationBadgeService> _logger;
        private readonly ITokenStore _tokenStore;
        private static readonly ConcurrentDictionary<string, (int Count, DateTime At)> _cache = new();
        private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

        public NotificationBadgeService(IClient client, ILogger<NotificationBadgeService> logger, ITokenStore tokenStore)
        {
            _client = client;
            _logger = logger;
            _tokenStore = tokenStore;
        }

        public void Invalidate(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                _cache.TryRemove(userId, out _);
            }
        }

        public async Task<int> GetUnreadCountAsync(ClaimsPrincipal user)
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

                var items = await _client.GetUserNotificationsFullAsync();
                var count = items?.Count(n => !n.IsRead) ?? 0;

                _cache[userId] = (count, DateTime.UtcNow);
                return count;
            }
            catch (Exception ex)
            {
                // Badge is a nice-to-have; never let it break page rendering
                _logger.LogWarning(ex, "Notification badge fetch failed for user {UserId}", userId);
                return 0;
            }
        }
    }
}
