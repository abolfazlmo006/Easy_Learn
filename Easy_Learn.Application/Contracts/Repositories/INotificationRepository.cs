using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface INotificationRepository : IGenericRepository<NotificationEntity>
    {
        Task DeleteAllForUser(string UserId);
        Task<List<GetNotificationDto>> GetByUser(string UserId);
    }
}
