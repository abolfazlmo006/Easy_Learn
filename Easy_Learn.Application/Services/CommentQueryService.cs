using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_Learn.Application.Services
{
    /// <summary>Read side of comments and replies.</summary>
    public class CommentQueryService : ICommentQueryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;

        public CommentQueryService(IUnitOfWork unitOfWork, IUserAccountManager userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task<List<CommentsDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Comment.GetCommentByAdmin(cancellationToken: cancellationToken);
        }

        public async Task<PagedDto<CommentsDto>> GetByCourse(int CourseId, string? UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            if (UserName != null)
            {
                var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
                var userRole = await _userManager.GetRolesAsync(user, cancellationToken);

                foreach (var item in userRole)
                {
                    if (item == "Teacher")
                    {
                        return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, "Teacher", page, pageSize, cancellationToken: cancellationToken);
                    }
                }
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, page: page, pageSize: pageSize, cancellationToken: cancellationToken);
            }
            else
            {
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, page: page, pageSize: pageSize, cancellationToken: cancellationToken);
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
