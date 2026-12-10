using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Create/update/delete of comments and replies.</summary>
    public interface ICommentCommandService
    {
        Task Delete(int Id, string userName, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateCommentDto dto, string UserName, int CourseId, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateCommentDto dto, string UserName, int Id, CancellationToken cancellationToken = default);

        // Reply methods
        Task<Response> AddReply(CreateCommentReplyDto dto, string userName, CancellationToken cancellationToken = default);
        Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId, CancellationToken cancellationToken = default);
        Task DeleteReply(int replyId, string userName, CancellationToken cancellationToken = default);
    }
}
