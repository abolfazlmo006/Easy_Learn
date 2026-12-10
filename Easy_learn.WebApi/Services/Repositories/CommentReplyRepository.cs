using Easy_Learn.Application.DTOs.CommentDto;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class CommentReplyRepository : GenericRepository<CommentReplyEntity>, ICommentReplyRepository
    {
        private readonly Easy_LearnDbContext _context;
        public CommentReplyRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<CommentReplyDto>> GetRepliesByCommentId(int commentId, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReplies
                .Where(r => r.CommentId == commentId)
                .Select(r => new CommentReplyDto
                {
                    Id = r.Id,
                    Title = r.Title,
                    DateTime = r.ModifiedAt ?? r.CreateTime,
                    Full_Name = r.User.Full_Name,
                    UserName = r.User.UserName,
                    CommentId = r.CommentId
                })
                .AsNoTrackingWithIdentityResolution()
                .ToListAsync(cancellationToken);
        }

        public async Task<List<CommentReplyDto>> GetRepliesByUser(string userName, CancellationToken cancellationToken = default)
        {
            return await _context.CommentReplies
                .Where(r => r.User.UserName == userName)
                .Select(r => new CommentReplyDto
                {
                    Id = r.Id,
                    Title = r.Title,
                    DateTime = r.ModifiedAt ?? r.CreateTime,
                    Full_Name = r.User.Full_Name,
                    UserName = r.User.UserName,
                    CommentId = r.CommentId
                })
                .AsNoTrackingWithIdentityResolution()
                .ToListAsync(cancellationToken);
        }
    }
}