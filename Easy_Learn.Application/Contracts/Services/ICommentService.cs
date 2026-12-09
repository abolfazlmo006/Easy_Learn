using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ICommentService
    {
        Task Delete(int Id , string userName);
        Task<Response> Add(CreateCommentDto dto , string UserName, int CourseId);
        Task<Response> Update(UpdateCommentDto dto , string UserName , int Id);
        Task<List<CommentsDto>> GetByCourse(int CourseId , string? UserName);
        Task<List<CommentsDto>> GetByUser(string UserName);
        Task<List<CommentsDto>> GetByAdmin();
        Task<Response> Verify(int CommentId);

        // Reply methods
        Task<Response> AddReply(CreateCommentReplyDto dto, string userName);
        Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId);
        Task DeleteReply(int replyId, string userName);
        Task<List<CommentReplyDto>> GetRepliesByComment(int commentId);

        // Reaction methods
        Task<Response> AddReaction(CreateCommentReactionDto dto, string userId);
        Task<Response> RemoveReaction(int commentId, string userId);
        Task<CommentReactionDto?> GetUserReactionStatus(int commentId, string userId);
    }
}
