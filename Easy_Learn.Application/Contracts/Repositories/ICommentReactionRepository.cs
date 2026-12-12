using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICommentReactionRepository : IGenericRepository<CommentReactionEntity>
    {
        Task<List<CommentReactionDto>> GetReactionsByCommentId(int commentId, CancellationToken cancellationToken = default);
        Task<int> GetLikeCount(int commentId, CancellationToken cancellationToken = default);
        Task<int> GetDislikeCount(int commentId, CancellationToken cancellationToken = default);
        Task<bool> HasUserReacted(string userId, int commentId, CancellationToken cancellationToken = default);
        Task<CommentReactionEntity?> GetUserReaction(string userId, int commentId, CancellationToken cancellationToken = default);
    }
}
