using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_Learn.Application.Services
{
    /// <summary>Create/update/delete of comments and replies.</summary>
    public class CommentCommandService : ICommentCommandService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;

        public CommentCommandService(IUnitOfWork unitOfWork, IMapper mapper, IUserAccountManager userManager, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateCommentDto dto, string UserName, int CourseId, CancellationToken cancellationToken = default)
        {
            var response = new Response();

            var map = _mapper.Map<CommentEntity>(dto);

            var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
            map.CreateTime = _timeProvider.GetUtcNow().UtcDateTime;
            map.UserId = user.Id;
            map.CourseId = CourseId;
            await _unitOfWork.Comment.Add(map, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.Message = "عملیات افزودن نظر با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int Id, string userName, CancellationToken cancellationToken = default)
        {
            var comment = await _unitOfWork.Comment.GetById(Id, cancellationToken: cancellationToken);
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var role = await _userManager.IsInRoleAsync(user, "Admin", cancellationToken);
            if (comment.UserId == user.Id || role)
            {
                await _unitOfWork.Comment.Delete(Id, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
        }

        public async Task<Response> Update(UpdateCommentDto dto, string UserName, int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var comment = await _unitOfWork.Comment.GetById(Id, cancellationToken: cancellationToken);
            var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);

            if (comment.UserId != user.Id)
            {
                response.Message = "عملیات ویرایش نظر با خطا مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            comment.Title = dto.Title;
            comment.ModifiedAt = _timeProvider.GetUtcNow().UtcDateTime;
            comment.IsSuccess = false;

            await _unitOfWork.Comment.Update(comment, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.Message = "عملیات ویرایش نظر با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<Response> AddReply(CreateCommentReplyDto dto, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                response.Message = "متن پاسخ نمی‌تواند خالی باشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Validation;
                return response;
            }

            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);

            var comment = await _unitOfWork.Comment.GetById(dto.CommentId, cancellationToken: cancellationToken);
            if (comment == null)
            {
                response.Message = "نظر یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            var reply = new CommentReplyEntity
            {
                Title = dto.Title,
                CommentId = dto.CommentId,
                UserId = user.Id,
                CreateTime = _timeProvider.GetUtcNow().UtcDateTime
            };

            await _unitOfWork.CommentReply.Add(reply, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            response.Message = "پاسخ با موفقیت اضافه شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                response.Message = "متن پاسخ نمی‌تواند خالی باشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Validation;
                return response;
            }

            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var reply = await _unitOfWork.CommentReply.GetById(replyId, cancellationToken: cancellationToken);

            if (reply == null)
            {
                response.Message = "پاسخ یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            if (reply.UserId != user.Id)
            {
                response.Message = "شما مجاز به ویرایش این پاسخ نیستید";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            reply.Title = dto.Title;
            reply.ModifiedAt = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.CommentReply.Update(reply, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.Message = "پاسخ با موفقیت ویرایش شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task DeleteReply(int replyId, string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var reply = await _unitOfWork.CommentReply.GetById(replyId, cancellationToken: cancellationToken);
            if (reply == null) return;
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin", cancellationToken);

            if (reply.UserId == user.Id || isAdmin)
            {
                await _unitOfWork.CommentReply.Delete(replyId, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
        }
    }
}
