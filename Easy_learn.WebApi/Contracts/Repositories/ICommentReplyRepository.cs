using Easy_learn.WebApi.DTOs.CommentDto;

namespace Easy_learn.WebApi.Contracts.Repositories
{
    public interface ICommentReplyRepository : IGenericRepository<CommentReplyEntity>
    {
        Task<List<CommentReplyDto>> GetRepliesByCommentId(int commentId);
        Task<List<CommentReplyDto>> GetRepliesByUser(string userName);
    }
}