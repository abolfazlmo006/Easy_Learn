using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.DTOs.CommentDto.Validators;
using Easy_Learn.Application.Contracts.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    public class CommentService : ICommentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ICurrentUser _currentUser;
        public CommentService(IUnitOfWork unitOfWork, IMapper mapper, UserManager<UserEntity> userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task<Response> Add(CreateCommentDto dto, string UserName, int CourseId)
        {
            var response = new Response();
            var Validator = new CreateCommentDtoValidator();
            var ValidationResult = await Validator.ValidateAsync(dto);

            if (!ValidationResult.IsValid)
            {
                response.errors = ValidationResult.Errors.Select(e => e.ErrorMessage).ToList();
                response.Message = "عملیات افزودن نظر با خطا مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            var map = _mapper.Map<CommentEntity>(dto);

            var user = await _userManager.FindByNameAsync(UserName);
            map.CreateTime = DateTime.Now;
            map.UserId = user.Id;
            map.CourseId = CourseId;
            await _unitOfWork.Comment.Add(map);
            await _unitOfWork.SaveChangesAsync();

            response.Message = "عملیات افزودن نظر با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int Id, string userName)
        {
            var comment = await _unitOfWork.Comment.GetById(Id);
            var user = await _userManager.FindByNameAsync(userName);
            var role = await _userManager.IsInRoleAsync(user, "Admin");
            if (comment.UserId == user.Id || role)
            {
                await _unitOfWork.Comment.Delete(Id);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<List<CommentsDto>> GetByAdmin()
        {
            return await _unitOfWork.Comment.GetCommentByAdmin();
        }

        public async Task<List<CommentsDto>> GetByCourse(int CourseId, string? UserName)
        {

            if (UserName != null)
            {
                var user = await _userManager.FindByNameAsync(UserName);
                var userRole = await _userManager.GetRolesAsync(user);

                foreach (var item in userRole)
                {
                    if (item == "Teacher")
                    {
                        return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName, "Teacher");
                    }
                }
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName);
            }
            else
            {
                return await _unitOfWork.Comment.GetCommentByCourse(CourseId, UserName);
            }

        }

        public async Task<List<CommentsDto>> GetByUser(string UserName)
        {
            return await _unitOfWork.Comment.GetCommentByUser(UserName);
        }

        public async Task<Response> Update(UpdateCommentDto dto, string UserName, int Id)
        {
            var response = new Response();
            var Validator = new UpdateCommentDtoValidator();
            var ValidationResult = await Validator.ValidateAsync(dto);

            if (!ValidationResult.IsValid)
            {
                response.errors = ValidationResult.Errors.Select(e => e.ErrorMessage).ToList();
                response.Message = "عملیات ویرایش نظر با خطا مواجه شد";
                response.SuccessFul = false;
                return response;
            }
            var comment = await _unitOfWork.Comment.GetById(Id);
            var user = await _userManager.FindByNameAsync(UserName);

            if (comment.UserId != user.Id)
            {
                response.Message = "عملیات ویرایش نظر با خطا مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            comment.Title = dto.Title;
            comment.ModifiedAt = DateTime.Now;
            comment.IsSuccess = false;

            await _unitOfWork.Comment.Update(comment);
            await _unitOfWork.SaveChangesAsync();

            response.Message = "عملیات ویرایش نظر با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<Response> Verify(int CommentId)
        {
            var response = new Response();
            var builder = await _unitOfWork.Comment.GetById(CommentId);
            if (builder == null)
            {
                response.Message = "نظر یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            var product = await _unitOfWork.Course.GetById(builder.CourseId);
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
                    : await _unitOfWork.User.GetWithIncludeId(_currentUser.UserName!, "Teacher");
                if (teacherId is null or 0 || teacherId != product.TeacherId)
                {
                    response.Message = "شما اجازه تایید این نظر را ندارید";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.Forbidden;
                    return response;
                }
            }
            var message = $"نظر برای محصول '<a href=\"/details/{product.Id}\">{product.Name}</a>' توسط ادمین تایید شد";
            await _unitOfWork.Comment.Verify(CommentId);
            await _unitOfWork.Notification.Add(new NotificationEntity()
            {
                UserId = builder.UserId,
                DateTime = DateTime.Now,
                Title = "نظر شما تایید شد",
                Message = message
            });
            await _unitOfWork.SaveChangesAsync();
            response.Message = "نظر با موفقیت تایید شد";
            response.SuccessFul = true;
            return response;
        }

        // Reply Methods
        public async Task<Response> AddReply(CreateCommentReplyDto dto, string userName)
        {
            var response = new Response();
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                response.Message = "متن پاسخ نمی‌تواند خالی باشد";
                response.SuccessFul = false;
                return response;
            }

            var user = await _userManager.FindByNameAsync(userName);
            
            var comment = await _unitOfWork.Comment.GetById(dto.CommentId);
            if (comment == null)
            {
                response.Message = "نظر یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            var reply = new CommentReplyEntity
            {
                Title = dto.Title,
                CommentId = dto.CommentId,
                UserId = user.Id,
                CreateTime = DateTime.Now
            };

            await _unitOfWork.CommentReply.Add(reply);
            await _unitOfWork.SaveChangesAsync();
            response.Message = "پاسخ با موفقیت اضافه شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId)
        {
            var response = new Response();
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                response.Message = "متن پاسخ نمی‌تواند خالی باشد";
                response.SuccessFul = false;
                return response;
            }

            var user = await _userManager.FindByNameAsync(userName);
            var reply = await _unitOfWork.CommentReply.GetById(replyId);

            if (reply == null)
            {
                response.Message = "پاسخ یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            if (reply.UserId != user.Id)
            {
                response.Message = "شما مجاز به ویرایش این پاسخ نیستید";
                response.SuccessFul = false;
                return response;
            }

            reply.Title = dto.Title;
            reply.ModifiedAt = DateTime.Now;
            await _unitOfWork.CommentReply.Update(reply);
            await _unitOfWork.SaveChangesAsync();

            response.Message = "پاسخ با موفقیت ویرایش شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task DeleteReply(int replyId, string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            var reply = await _unitOfWork.CommentReply.GetById(replyId);
            if (reply == null) return;
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            if (reply.UserId == user.Id || isAdmin)
            {
                await _unitOfWork.CommentReply.Delete(replyId);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<List<CommentReplyDto>> GetRepliesByComment(int commentId)
        {
            return await _unitOfWork.CommentReply.GetRepliesByCommentId(commentId);
        }

        // Reaction Methods
        public async Task<Response> AddReaction(CreateCommentReactionDto dto, string userId)
        {
            var response = new Response();

            var comment = await _unitOfWork.Comment.GetById(dto.CommentId);
            if (comment == null)
            {
                response.Message = "کامنت یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            var existingReaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, dto.CommentId);

            if (existingReaction != null)
            {
                if (existingReaction.IsLike == dto.IsLike)
                {
                    // Same reaction exists, remove it (toggle off)
                    await _unitOfWork.CommentReaction.Delete(existingReaction.Id);
                    await _unitOfWork.SaveChangesAsync();
                    response.Message = dto.IsLike ? "لایک حذف شد" : "دیسلایک حذف شد";
                    response.SuccessFul = true;
                    return response;
                }
                else
                {
                    // Different reaction, update it
                    existingReaction.IsLike = dto.IsLike;
                    await _unitOfWork.CommentReaction.Update(existingReaction);
                    await _unitOfWork.SaveChangesAsync();
                    response.Message = dto.IsLike ? "لایک شد" : "دیسلایک شد";
                    response.SuccessFul = true;
                    return response;
                }
            }

            var reaction = new CommentReactionEntity
            {
                UserId = userId,
                CommentId = dto.CommentId,
                IsLike = dto.IsLike,
                CreateTime = DateTime.Now
            };

            try
            {
                await _unitOfWork.CommentReaction.Add(reaction);
                // The unique-index violation surfaces here, at the single commit point.
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateReactionViolation(ex))
            {
                // A concurrent request inserted the same (CommentId, UserId) reaction
                // between the check above and this insert, so the unique index rejected
                // ours. Report the reaction that actually won the race as success.
                var concurrent = await _unitOfWork.CommentReaction.GetUserReaction(userId, dto.CommentId);
                if (concurrent == null)
                {
                    throw;
                }

                response.Message = concurrent.IsLike == dto.IsLike
                    ? (dto.IsLike ? "لایک شد" : "دیسلایک شد")
                    : "واکنش شما قبلاً ثبت شده است";
                response.SuccessFul = true;
                return response;
            }

            response.Message = dto.IsLike ? "لایک شد" : "دیسلایک شد";
            response.SuccessFul = true;
            return response;
        }

        /// <summary>
        /// True only for a unique-index violation on (CommentId, UserId). Other
        /// <see cref="DbUpdateException"/>s must keep propagating.
        /// </summary>
        private static bool IsDuplicateReactionViolation(DbUpdateException exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                // SQL Server: 2601 = duplicate key row in a unique index,
                // 2627 = unique constraint violation.
                if (current is SqlException { Number: 2601 or 2627 })
                {
                    return true;
                }
            }

            // Wrapped/proxied providers may hide SqlException; the index name is specific.
            return exception.ToString().Contains("IX_CommentReactions_CommentId_UserId", StringComparison.Ordinal);
        }

        public async Task<Response> RemoveReaction(int commentId, string userId)
        {
            var response = new Response();
            var reaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, commentId);

            if (reaction != null)
            {
                await _unitOfWork.CommentReaction.Delete(reaction.Id);
                await _unitOfWork.SaveChangesAsync();
            }

            response.Message = "واکنش حذف شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<CommentReactionDto?> GetUserReactionStatus(int commentId, string userId)
        {
            var reaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, commentId);
            if (reaction == null) return null;

            return new CommentReactionDto
            {
                Id = reaction.Id,
                CommentId = reaction.CommentId,
                UserId = reaction.UserId,
                IsLike = reaction.IsLike,
                CreateTime = reaction.CreateTime
            };
        }
    }
}
