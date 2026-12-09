using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICommentReplyRepository : IGenericRepository<CommentReplyEntity>
    {
        Task<List<CommentReplyDto>> GetRepliesByCommentId(int commentId);
        Task<List<CommentReplyDto>> GetRepliesByUser(string userName);
    }
}