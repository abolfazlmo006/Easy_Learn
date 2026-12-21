
using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Application.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;

        public NotificationService(IUserAccountManager userManager, IUnitOfWork unitOfWork, ICurrentUser currentUser)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task DeleteAllForUser(string UserNane, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, UserNane, cancellationToken);
            await _unitOfWork.Notification.DeleteAllForUser(user.Id, cancellationToken: cancellationToken);
        }

        public async Task<bool> DeleteForUser(string userName, int notificationId, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            return await _unitOfWork.Notification.DeleteForUser(user.Id, notificationId, cancellationToken);
        }

        public async Task<bool> MarkAsRead(string userName, int notificationId, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            return await _unitOfWork.Notification.MarkAsRead(user.Id, notificationId, cancellationToken);
        }

        public async Task MarkAllAsRead(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            await _unitOfWork.Notification.MarkAllAsRead(user.Id, cancellationToken);
        }

        public async Task<List<GetNotificationDto>> GetByUser(string UserNane, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, UserNane, cancellationToken);
            var result = await _unitOfWork.Notification.GetByUser(user.Id, cancellationToken: cancellationToken);
            return result;
        }

        public Task<int> Broadcast(string title, string message, string audience, CancellationToken cancellationToken = default)
        {
            // Same audience semantics as before: blank/"all" targets everyone, anything
            // else is a single role name. The insert is set-based, so no user ids are loaded.
            var roleName = string.IsNullOrWhiteSpace(audience) || audience == "all" ? null : audience;
            return _unitOfWork.Notification.Broadcast(title, message, roleName, DateTime.UtcNow, cancellationToken);
        }
    }
}
