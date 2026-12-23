using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class CommentRepository : GenericRepository<CommentEntity>, ICommentRepository
    {
        private readonly Easy_LearnDbContext _context;
        public CommentRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            // Soft delete: the DbContext turns Remove into IsDeleted/DeletedAt.
            var comment = await _context.Comments.FindAsync(new object[] { Id }, cancellationToken);
            if (comment == null)
            {
                return;
            }

            _context.Comments.Remove(comment);
        }

        public async Task<List<CommentsDto>> GetCommentByAdmin(CancellationToken cancellationToken = default)
        {
            // Admin screen: include soft-deleted comments (and their soft-deleted authors)
            // so they can be audited; the view marks them as deleted.
            return await _context.Comments.IgnoreQueryFilters().Select(c => new CommentsDto()
            {
                Id = c.Id,
                DateTime = (DateTime)(c.ModifiedAt == null ? c.CreateTime : c.ModifiedAt),
                Full_Name = c.User.Full_Name,
                IsSuccess = c.IsSuccess,
                Private = c.Private,
                Title = c.Title,
                CourseId = c.CourseId,
                IsDeleted = c.IsDeleted,
                IsCourseAvailable = _context.Courses.Any(course => course.Id == c.CourseId && course.Status == CourseStatus.Approved),
                LikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && r.IsLike),
                DislikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && !r.IsLike),
                ReplyCount = _context.CommentReplies.Count(r => r.CommentId == c.Id)
            }).AsNoTrackingWithIdentityResolution().ToListAsync(cancellationToken);
        }

        public async Task<PagedDto<CommentsDto>> GetCommentByCourse(int CourseId, string UserName, string Role = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);

            // A comment of a soft-deleted course is not public: filter on the course
            // explicitly instead of relying on a cross-entity global filter.
            var query = _context.Comments
                .AsNoTracking()
                .Where(c => !c.Course.IsDeleted
                    && c.IsSuccess
                    && c.CourseId == CourseId
                    && (Role == "Teacher" || !c.Private || c.User.UserName == UserName));

            var total = await query.CountAsync(cancellationToken);

            var comments = await query.OrderBy(c => c.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(c => new CommentsDto()
            {
                Id = c.Id,
                DateTime = (DateTime)(c.ModifiedAt == null ? c.CreateTime : c.ModifiedAt),
                Full_Name = c.User.Full_Name,
                IsSuccess = c.IsSuccess,
                Private = c.Private,
                Title = c.Title,
                CourseId = c.CourseId,
                UserName = c.User.UserName,
                IsDeleted = c.IsDeleted,
                IsCourseAvailable = _context.Courses.Any(course => course.Id == c.CourseId && course.Status == CourseStatus.Approved),
                LikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && r.IsLike),
                DislikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && !r.IsLike),
                ReplyCount = _context.CommentReplies.Count(r => r.CommentId == c.Id),
                Replies = _context.CommentReplies.Where(r => r.CommentId == c.Id)
                    .Select(r => new CommentReplyDto
                    {
                        Id = r.Id,
                        Title = r.Title,
                        DateTime = r.ModifiedAt ?? r.CreateTime,
                        Full_Name = r.User.Full_Name,
                        UserName = r.User.UserName,
                        CommentId = r.CommentId
                    }).ToList()
            }).ToListAsync(cancellationToken);

            // Get user reactions if user is logged in
            if (UserName != null)
            {
                var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == UserName, cancellationToken);
                if (user != null)
                {
                    var userReactions = await _context.CommentReactions
                        .AsNoTracking()
                        .Where(r => r.UserId == user.Id && comments.Select(c => c.Id).Contains(r.CommentId))
                        .ToListAsync(cancellationToken);

                    foreach (var comment in comments)
                    {
                        var userReaction = userReactions.FirstOrDefault(r => r.CommentId == comment.Id);
                        comment.UserReaction = userReaction != null ? userReaction.IsLike : (bool?)null;
                    }
                }
            }

            return Paging.ToPage(comments, page, pageSize, total);
        }

        public async Task<List<CommentsDto>> GetCommentByUser(string UserName, CancellationToken cancellationToken = default)
        {
            return await _context.Comments.Select(c => new CommentsDto()
            {
                Id = c.Id,
                DateTime = (DateTime)(c.ModifiedAt == null ? c.CreateTime : c.ModifiedAt),
                Full_Name = c.User.Full_Name,
                IsSuccess = c.IsSuccess,
                Private = c.Private,
                Title = c.Title,
                CourseId = c.CourseId,
                UserName = c.User.UserName,
                IsDeleted = c.IsDeleted,
                IsCourseAvailable = _context.Courses.Any(course => course.Id == c.CourseId && course.Status == CourseStatus.Approved),
                LikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && r.IsLike),
                DislikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && !r.IsLike),
                ReplyCount = _context.CommentReplies.Count(r => r.CommentId == c.Id)
            }).AsNoTrackingWithIdentityResolution().Where(c => c.IsSuccess && c.UserName == UserName).ToListAsync(cancellationToken);
        }

        public async Task<(List<CommentsDto> Items, int Total)> GetRecentByUser(string UserName, int take, CancellationToken cancellationToken = default)
        {
            var query = _context.Comments
                .AsNoTracking()
                .Where(c => c.IsSuccess && c.User.UserName == UserName);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(c => c.ModifiedAt ?? c.CreateTime)
                .ThenByDescending(c => c.Id)
                .Take(take)
                .Select(c => new CommentsDto()
                {
                    Id = c.Id,
                    DateTime = (DateTime)(c.ModifiedAt == null ? c.CreateTime : c.ModifiedAt),
                    Full_Name = c.User.Full_Name,
                    IsSuccess = c.IsSuccess,
                    Private = c.Private,
                    Title = c.Title,
                    CourseId = c.CourseId,
                    UserName = c.User.UserName,
                    IsDeleted = c.IsDeleted,
                    IsCourseAvailable = _context.Courses.Any(course => course.Id == c.CourseId && course.Status == CourseStatus.Approved),
                    LikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && r.IsLike),
                    DislikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && !r.IsLike),
                    ReplyCount = _context.CommentReplies.Count(r => r.CommentId == c.Id)
                })
                .ToListAsync(cancellationToken);

            return (items, total);
        }

        public async Task Verify(int CommentId, CancellationToken cancellationToken = default)
        {
            var comment = await GetById(CommentId, cancellationToken);

            comment.IsSuccess = true;
        }
    }
}
