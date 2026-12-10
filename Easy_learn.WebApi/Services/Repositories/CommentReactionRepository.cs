using Easy_Learn.Application.DTOs.CommentDto;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class CommentReactionRepository : GenericRepository<CommentReactionEntity>, ICommentReactionRepository
    {
        private readonly Easy_LearnDbContext _context;
        public CommentReactionRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<CommentReactionDto>> GetReactionsByCommentId(int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReactions
                .Where(r => r.CommentId == commentId)
                .Select(r => new CommentReactionDto
                {
                    Id = r.Id,
                    CommentId = r.CommentId,
                    UserId = r.UserId,
                    UserName = r.User.UserName,
                    IsLike = r.IsLike,
                    CreateTime = r.CreateTime
                })
                .AsNoTrackingWithIdentityResolution()
                .ToListAsync(cancellationToken);
        }

        public async Task<int> GetLikeCount(int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReactions
                .CountAsync(r => r.CommentId == commentId && r.IsLike, cancellationToken);
        }

        public async Task<int> GetDislikeCount(int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReactions
                .CountAsync(r => r.CommentId == commentId && !r.IsLike, cancellationToken);
        }

        public async Task<bool> HasUserReacted(string userId, int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReactions
                .AnyAsync(r => r.UserId == userId && r.CommentId == commentId, cancellationToken);
        }

        public async Task<CommentReactionEntity?> GetUserReaction(string userId, int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReactions
                .FirstOrDefaultAsync(r => r.UserId == userId && r.CommentId == commentId, cancellationToken);
        }
    }
}