using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface INotificationService
    {
        Task DeleteAllForUser(string UserNane);
        Task<List<GetNotificationDto>> GetByUser(string UserNane);

        /// <summary>Send one notification to every user of an audience. Returns the number created.</summary>
        Task<int> Broadcast(string title, string message, string audience);
    }
}
