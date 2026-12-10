using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_Learn.Application.Services
{
    /// <summary>Approval of comments by admins or the course's teacher.</summary>
    public class CommentModerationService : ICommentModerationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;

        public CommentModerationService(IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Verify(int CommentId, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var builder = await _unitOfWork.Comment.GetById(CommentId, cancellationToken: cancellationToken);
            if (builder == null)
            {
                response.Message = "نظر یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            var product = await _unitOfWork.Course.GetById(builder.CourseId, cancellationToken: cancellationToken);
            if (product == null)
            {
                response.Message = "دوره یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            // Admins may moderate any comment; a teacher only comments on their own courses.
            if (!_currentUser.IsInRole(RoleNames.Admin))
            {
                var teacherId = string.IsNullOrWhiteSpace(_currentUser.UserName)
                    ? null
                    : await _unitOfWork.User.GetWithIncludeId(_currentUser.UserName!, "Teacher", cancellationToken: cancellationToken);
                if (teacherId is null or 0 || teacherId != product.TeacherId)
                {
                    response.Message = "شما اجازه تایید این نظر را ندارید";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.Forbidden;
                    return response;
                }
            }
            var message = $"نظر برای محصول '<a href=\"/details/{product.Id}\">{product.Name}</a>' توسط ادمین تایید شد";
            await _unitOfWork.Comment.Verify(CommentId, cancellationToken: cancellationToken);
            await _unitOfWork.Notification.Add(new NotificationEntity()
            {
                UserId = builder.UserId,
                DateTime = _timeProvider.GetUtcNow().UtcDateTime,
                Title = "نظر شما تایید شد",
                Message = message
            }, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            response.Message = "نظر با موفقیت تایید شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
