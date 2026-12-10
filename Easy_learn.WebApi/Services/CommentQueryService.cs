using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_learn.WebApi.Services
{
    /// <summary>Read side of comments and replies.</summary>
    public class CommentQueryService : ICommentQueryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<UserEntity> _userManager;

        public CommentQueryService(IUnitOfWork unitOfWork, UserManager<UserEntity> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        public async Task<List<CommentsDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Comment.GetCommentByAdmin(cancellationToken: cancellationToken);
        }

        public async Task<List<CommentsDto>> GetByCourse(int CourseId, string? UserName, CancellationToken cancellationToken = default)
        {
            if (UserName != null)
            {
                var user = await _userManager.FindByNameAsync(UserName);
                var userRole = await _userManager.GetRolesAsync(user);

                foreach (var item in userRole)
                {
                    if (item == "Teacher")
                    {
                        return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, "Teacher", cancellationToken: cancellationToken);
                    }
                }
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, cancellationToken: cancellationToken);
            }
            else
            {
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, cancellationToken: cancellationToken);
            }
        }

        public async Task<List<CommentsDto>> GetByUser(string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Comment.GetCommentByUser(UserName, cancellationToken: cancellationToken);
        }

        public async Task<List<CommentReplyDto>> GetRepliesByComment(int commentId, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.CommentReply.GetRepliesByCommentId(commentId, cancellationToken: cancellationToken);
        }
    }
}
