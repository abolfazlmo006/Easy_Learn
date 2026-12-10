using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Likes/dislikes on comments.</summary>
    public interface ICommentReactionService
    {
        Task<Response> AddReaction(CreateCommentReactionDto dto, string userId, CancellationToken cancellationToken = default);
        Task<Response> RemoveReaction(int commentId, string userId, CancellationToken cancellationToken = default);
        Task<CommentReactionDto?> GetUserReactionStatus(int commentId, string userId, CancellationToken cancellationToken = default);
    }
}
