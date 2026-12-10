using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Likes/dislikes on comments. The reacting user is the current caller.</summary>
    public interface ICommentReactionService
    {
        Task<Response> AddReaction(CreateCommentReactionDto dto, CancellationToken cancellationToken = default);
        Task<Response> RemoveReaction(int commentId, CancellationToken cancellationToken = default);
        Task<CommentReactionDto?> GetUserReactionStatus(int commentId, CancellationToken cancellationToken = default);
    }
}
