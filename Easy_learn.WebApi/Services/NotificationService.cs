
using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_learn.WebApi.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<UserEntity> _userManager;

        public NotificationService(UserManager<UserEntity> userManager, IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
        }

        public async Task DeleteAllForUser(string UserNane)
        {
            var user = await _userManager.FindByNameAsync(UserNane);
            await _unitOfWork.Notification.DeleteAllForUser(user.Id);
        }

        public async Task<List<GetNotificationDto>> GetByUser(string UserNane)
        {
            var user = await _userManager.FindByNameAsync(UserNane);
            var result = await _unitOfWork.Notification.GetByUser(user.Id);
            return result;
        }

        public async Task<int> Broadcast(string title, string message, string audience)
        {
            List<string> userIds;
            if (string.IsNullOrWhiteSpace(audience) || audience == "all")
            {
                userIds = await _unitOfWork.Notification.GetAllUserIds();
            }
            else
            {
                var users = await _userManager.GetUsersInRoleAsync(audience);
                userIds = users.Select(u => u.Id).ToList();
            }

            if (!userIds.Any())
            {
                return 0;
            }

            var now = DateTime.UtcNow;
            await _unitOfWork.Notification.AddRange(userIds.Select(id => new NotificationEntity
            {
                Title = title,
                Message = message,
                UserId = id,
                DateTime = now
            }));

            return await _unitOfWork.SaveChangesAsync();
        }
    }
}
