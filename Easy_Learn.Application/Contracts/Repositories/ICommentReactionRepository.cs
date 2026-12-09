using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICommentReactionRepository : IGenericRepository<CommentReactionEntity>
    {
        Task<List<CommentReactionDto>> GetReactionsByCommentId(int commentId);
        Task<int> GetLikeCount(int commentId);
        Task<int> GetDislikeCount(int commentId);
        Task<bool> HasUserReacted(string userId, int commentId);
        Task<CommentReactionEntity?> GetUserReaction(string userId, int commentId);
    }
}