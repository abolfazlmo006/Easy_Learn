using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ICommentService
    {
        Task Delete(int Id , string userName, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateCommentDto dto , string UserName, int CourseId, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateCommentDto dto , string UserName , int Id, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetByCourse(int CourseId , string? UserName, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetByUser(string UserName, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetByAdmin(CancellationToken cancellationToken = default);
        Task<Response> Verify(int CommentId, CancellationToken cancellationToken = default);

        // Reply methods
        Task<Response> AddReply(CreateCommentReplyDto dto, string userName, CancellationToken cancellationToken = default);
        Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId, CancellationToken cancellationToken = default);
        Task DeleteReply(int replyId, string userName, CancellationToken cancellationToken = default);
        Task<List<CommentReplyDto>> GetRepliesByComment(int commentId, CancellationToken cancellationToken = default);

        // Reaction methods
        Task<Response> AddReaction(CreateCommentReactionDto dto, string userId, CancellationToken cancellationToken = default);
        Task<Response> RemoveReaction(int commentId, string userId, CancellationToken cancellationToken = default);
        Task<CommentReactionDto?> GetUserReactionStatus(int commentId, string userId, CancellationToken cancellationToken = default);
    }
}
