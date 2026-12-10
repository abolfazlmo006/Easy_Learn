using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface INotificationRepository : IGenericRepository<NotificationEntity>
    {
        Task DeleteAllForUser(string UserId, CancellationToken cancellationToken = default);
        Task<List<GetNotificationDto>> GetByUser(string UserId, CancellationToken cancellationToken = default);
        /// <summary>Ids of every (non soft-deleted) user - used by broadcast.</summary>
        Task<List<string>> GetAllUserIds(CancellationToken cancellationToken = default);
        Task AddRange(IEnumerable<NotificationEntity> notifications, CancellationToken cancellationToken = default);
    }
}
