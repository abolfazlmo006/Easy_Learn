using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.Contracts.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Infrastructure.Services
{
    /// <summary>Likes/dislikes on comments, including the concurrent-insert race handling.</summary>
    public class CommentReactionService : ICommentReactionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;

        public CommentReactionService(IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> AddReaction(CreateCommentReactionDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var userId = _currentUser.UserId!;

            var comment = await _unitOfWork.Comment.GetById(dto.CommentId, cancellationToken: cancellationToken);
            if (comment == null)
            {
                response.Message = "کامنت یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            var existingReaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, dto.CommentId, cancellationToken: cancellationToken);

            if (existingReaction != null)
            {
                if (existingReaction.IsLike == dto.IsLike)
                {
                    // Same reaction exists, remove it (toggle off)
                    await _unitOfWork.CommentReaction.Delete(existingReaction.Id, cancellationToken: cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
                    response.Message = dto.IsLike ? "لایک حذف شد" : "دیسلایک حذف شد";
                    response.SuccessFul = true;
                    return response;
                }
                else
                {
                    // Different reaction, update it
                    existingReaction.IsLike = dto.IsLike;
                    await _unitOfWork.CommentReaction.Update(existingReaction, cancellationToken: cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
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
                CreateTime = _timeProvider.GetUtcNow().UtcDateTime
            };

            try
            {
                await _unitOfWork.CommentReaction.Add(reaction, cancellationToken: cancellationToken);
                // The unique-index violation surfaces here, at the single commit point.
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
            catch (DbUpdateException ex) when (IsDuplicateReactionViolation(ex))
            {
                // A concurrent request inserted the same (CommentId, UserId) reaction
                // between the check above and this insert, so the unique index rejected
                // ours. Report the reaction that actually won the race as success.
                var concurrent = await _unitOfWork.CommentReaction.GetUserReaction(userId, dto.CommentId, cancellationToken: cancellationToken);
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

        public async Task<Response> RemoveReaction(int commentId, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var userId = _currentUser.UserId!;
            var reaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, commentId, cancellationToken: cancellationToken);

            if (reaction != null)
            {
                await _unitOfWork.CommentReaction.Delete(reaction.Id, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }

            response.Message = "واکنش حذف شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<CommentReactionDto?> GetUserReactionStatus(int commentId, CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId!;
            var reaction = await _unitOfWork.CommentReaction.GetUserReaction(userId, commentId, cancellationToken: cancellationToken);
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
