
using Easy_Learn.Application.DTOs.NotificationDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class NotificationRepository : GenericRepository<NotificationEntity>, INotificationRepository
    {
        // Raw SQL bypasses the User global query filter, so the soft-delete predicate is
        // explicit. Table/column names come from the migrations (AspNetUsers etc.).
        private const string InsertForEveryone = """
            INSERT INTO Notifications (Title, Message, UserId, DateTime)
            SELECT {0}, {1}, u.Id, {2}
            FROM AspNetUsers AS u
            WHERE u.IsDeleted = 0
            """;

        private const string InsertForRole = """
            INSERT INTO Notifications (Title, Message, UserId, DateTime)
            SELECT {0}, {1}, u.Id, {2}
            FROM AspNetUsers AS u
            INNER JOIN AspNetUserRoles AS ur ON ur.UserId = u.Id
            INNER JOIN AspNetRoles AS r ON r.Id = ur.RoleId
            WHERE u.IsDeleted = 0 AND r.NormalizedName = {3}
            """;

        private readonly Easy_LearnDbContext _context;
        public NotificationRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task DeleteAllForUser(string UserId, CancellationToken cancellationToken = default)
        {
            await _context.Notifications.Where(n => n.UserId == UserId).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<bool> DeleteForUser(string userId, int notificationId, CancellationToken cancellationToken = default)
        {
            var deleted = await _context.Notifications
                .Where(n => n.Id == notificationId && n.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);
            return deleted > 0;
        }

        public async Task<bool> MarkAsRead(string userId, int notificationId, CancellationToken cancellationToken = default)
        {
            var updated = await _context.Notifications
                .Where(n => n.Id == notificationId && n.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true), cancellationToken);
            return updated > 0;
        }

        public async Task MarkAllAsRead(string userId, CancellationToken cancellationToken = default)
        {
            await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true), cancellationToken);
        }

        public async Task<List<GetNotificationDto>> GetByUser(string UserId, CancellationToken cancellationToken = default)
        {
            var result = await _context.Notifications.AsNoTracking().Where(n => n.UserId == UserId).Select(n => new GetNotificationDto()
            {
                Id = n.Id,
                DateTime = n.DateTime,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead
            }).ToListAsync(cancellationToken);
            return result;
        }

        public async Task<List<GetNotificationDto>> GetRecentByUser(string userId, int take, CancellationToken cancellationToken = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.DateTime)
                .ThenByDescending(n => n.Id)
                .Take(take)
                .Select(n => new GetNotificationDto()
                {
                    Id = n.Id,
                    DateTime = n.DateTime,
                    Title = n.Title,
                    Message = n.Message,
                    IsRead = n.IsRead
                })
                .ToListAsync(cancellationToken);
        }

        public Task<int> GetUnreadCount(string userId, CancellationToken cancellationToken = default)
        {
            return _context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId && !n.IsRead)
                .CountAsync(cancellationToken);
        }

        public Task<int> Broadcast(string title, string message, string? roleName, DateTime dateTime, CancellationToken cancellationToken = default)
        {
            if (roleName is null)
            {
                return _context.Database.ExecuteSqlRawAsync(
                    InsertForEveryone, [title, message, dateTime], cancellationToken);
            }

            // Identity compares roles by their normalized (upper-invariant) name.
            return _context.Database.ExecuteSqlRawAsync(
                InsertForRole, [title, message, dateTime, roleName.ToUpperInvariant()], cancellationToken);
        }
    }
}
