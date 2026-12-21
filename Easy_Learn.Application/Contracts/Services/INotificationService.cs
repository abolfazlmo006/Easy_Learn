using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface INotificationService
    {
        Task DeleteAllForUser(string UserNane, CancellationToken cancellationToken = default);
        Task<bool> DeleteForUser(string userName, int notificationId, CancellationToken cancellationToken = default);
        Task<bool> MarkAsRead(string userName, int notificationId, CancellationToken cancellationToken = default);
        Task MarkAllAsRead(string userName, CancellationToken cancellationToken = default);
        Task<List<GetNotificationDto>> GetByUser(string UserNane, CancellationToken cancellationToken = default);

        /// <summary>Send one notification to every user of an audience. Returns the number created.</summary>
        Task<int> Broadcast(string title, string message, string audience, CancellationToken cancellationToken = default);
    }
}
