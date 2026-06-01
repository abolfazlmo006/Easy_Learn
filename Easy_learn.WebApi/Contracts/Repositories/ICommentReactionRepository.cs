using Easy_learn.WebApi.DTOs.CommentDto;

namespace Easy_learn.WebApi.Contracts.Repositories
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