
using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class NotificationRepository : GenericRepository<NotificationEntity>, INotificationRepository
    {
        private readonly Easy_LearnDbContext _context;
        public NotificationRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task DeleteAllForUser(string UserId, CancellationToken cancellationToken = default)
        {
            await _context.Notifications.Where(n => n.UserId == UserId).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<GetNotificationDto>> GetByUser(string UserId, CancellationToken cancellationToken = default)
        {
            var result = await _context.Notifications.AsNoTracking().Where(n => n.UserId == UserId).Select(n=> new GetNotificationDto()
            {
                Id = n.Id,
                DateTime = n.DateTime,
                Title = n.Title,
                Message = n.Message
            }).ToListAsync(cancellationToken);
            return result;
        }

        public async Task<List<string>> GetAllUserIds(CancellationToken cancellationToken = default)
        {
            return await _context.Users.AsNoTracking().Select(u => u.Id).ToListAsync(cancellationToken);
        }

        public Task AddRange(IEnumerable<NotificationEntity> notifications, CancellationToken cancellationToken = default)
        {
            _context.Notifications.AddRange(notifications);
            return Task.CompletedTask;
        }
    }
}
