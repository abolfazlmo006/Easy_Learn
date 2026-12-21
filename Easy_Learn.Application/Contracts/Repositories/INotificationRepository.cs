using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface INotificationRepository : IGenericRepository<NotificationEntity>
    {
        Task DeleteAllForUser(string UserId, CancellationToken cancellationToken = default);
        Task<bool> DeleteForUser(string userId, int notificationId, CancellationToken cancellationToken = default);
        Task<bool> MarkAsRead(string userId, int notificationId, CancellationToken cancellationToken = default);
        Task MarkAllAsRead(string userId, CancellationToken cancellationToken = default);
        Task<List<GetNotificationDto>> GetByUser(string UserId, CancellationToken cancellationToken = default);
        Task<List<GetNotificationDto>> GetRecentByUser(string userId, int take, CancellationToken cancellationToken = default);
        Task<int> GetUnreadCount(string userId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Inserts one notification per matching (non soft-deleted) user in a single set-based
        /// statement: every user when <paramref name="roleName"/> is null, otherwise the users in
        /// that role. Returns the number of notifications created.
        /// </summary>
        Task<int> Broadcast(string title, string message, string? roleName, DateTime dateTime, CancellationToken cancellationToken = default);
    }
}
