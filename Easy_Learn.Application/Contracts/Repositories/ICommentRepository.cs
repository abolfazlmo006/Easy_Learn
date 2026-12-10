using Easy_Learn.Application.DTOs.CommentDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICommentRepository : IGenericRepository<CommentEntity>
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetCommentByCourse(int CourseId, string UserName, string Role = null, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetCommentByUser(string UserName, CancellationToken cancellationToken = default);
        /// <summary>Newest <paramref name="take"/> successful comments of a user plus the total, paged in SQL.</summary>
        Task<(List<CommentsDto> Items, int Total)> GetRecentByUser(string UserName, int take, CancellationToken cancellationToken = default);
        Task<List<CommentsDto>> GetCommentByAdmin(CancellationToken cancellationToken = default);
        Task Verify(int CommentId, CancellationToken cancellationToken = default);
    }
}
