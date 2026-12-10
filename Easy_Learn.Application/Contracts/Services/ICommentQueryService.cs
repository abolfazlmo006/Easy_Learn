using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Read side of comments and replies.</summary>
    public interface ICommentQueryService
    {
        Task<List<CommentsDto>> GetByCourse(int CourseId, string? UserName, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetByUser(string UserName, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetByAdmin(CancellationToken cancellationToken = default);
        Task<List<CommentReplyDto>> GetRepliesByComment(int commentId, CancellationToken cancellationToken = default);
    }
}
