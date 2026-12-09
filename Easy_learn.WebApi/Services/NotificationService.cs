
using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_learn.WebApi.Services
{
    public class NotificationService : INotificationService
    { 
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<UserEntity> _userManager;
        private readonly Easy_LearnDbContext _context;

        public NotificationService(UserManager<UserEntity> userManager, IUnitOfWork unitOfWork, Easy_LearnDbContext context)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
            _context = context;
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
                userIds = await _context.Users.AsNoTracking().Select(u => u.Id).ToListAsync();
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
            _context.Notifications.AddRange(userIds.Select(id => new NotificationEntity
            {
                Title = title,
                Message = message,
                UserId = id,
                DateTime = now
            }));

            return await _context.SaveChangesAsync();
        }
    }
}
