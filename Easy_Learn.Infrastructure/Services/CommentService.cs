using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.Services;
using AutoMapper;

namespace Easy_Learn.Infrastructure.Services
{
    /// <summary>
    /// Facade over the comment responsibilities: reads, commands, moderation
    /// and reactions each live in their own service. This class keeps the
    /// stable <see cref="ICommentService"/> surface for controllers.
    /// </summary>
    public class CommentService : ICommentService
    {
        private readonly ICommentQueryService _query;
        private readonly ICommentCommandService _command;
        private readonly ICommentModerationService _moderation;
        private readonly ICommentReactionService _reaction;

        public CommentService(
            ICommentQueryService query,
            ICommentCommandService command,
            ICommentModerationService moderation,
            ICommentReactionService reaction)
        {
            _query = query;
            _command = command;
            _moderation = moderation;
            _reaction = reaction;
        }

        /// <summary>
        /// Composition constructor kept for callers (and tests) that build the
        /// service by hand from its original dependencies. Internal so that the
        /// DI container only sees the composed constructor above.
        /// </summary>
        internal CommentService(IUnitOfWork unitOfWork, IMapper mapper, IUserAccountManager userManager, ICurrentUser currentUser, TimeProvider timeProvider)
            : this(
                new CommentQueryService(unitOfWork, userManager, currentUser),
                new CommentCommandService(unitOfWork, mapper, userManager, currentUser, timeProvider),
                new CommentModerationService(unitOfWork, currentUser, timeProvider),
                new CommentReactionService(unitOfWork, currentUser, timeProvider))
        {
        }

        public Task<Response> Add(CreateCommentDto dto, string UserName, int CourseId, CancellationToken cancellationToken = default)
            => _command.Add(dto, UserName, CourseId, cancellationToken);

        public Task Delete(int Id, string userName, CancellationToken cancellationToken = default)
            => _command.Delete(Id, userName, cancellationToken);

        public Task<List<CommentsDto>> GetByAdmin(CancellationToken cancellationToken = default)
            => _query.GetByAdmin(cancellationToken);

        public Task<PagedDto<CommentsDto>> GetByCourse(int CourseId, string? UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
            => _query.GetByCourse(CourseId, UserName, page, pageSize, cancellationToken);

        public Task<List<CommentsDto>> GetByUser(string UserName, CancellationToken cancellationToken = default)
            => _query.GetByUser(UserName, cancellationToken);

        public Task<Response> Update(UpdateCommentDto dto, string UserName, int Id, CancellationToken cancellationToken = default)
            => _command.Update(dto, UserName, Id, cancellationToken);

        public Task<Response> Verify(int CommentId, CancellationToken cancellationToken = default)
            => _moderation.Verify(CommentId, cancellationToken);

        public Task<Response> AddReply(CreateCommentReplyDto dto, string userName, CancellationToken cancellationToken = default)
            => _command.AddReply(dto, userName, cancellationToken);

        public Task<Response> UpdateReply(UpdateCommentReplyDto dto, string userName, int replyId, CancellationToken cancellationToken = default)
            => _command.UpdateReply(dto, userName, replyId, cancellationToken);

        public Task DeleteReply(int replyId, string userName, CancellationToken cancellationToken = default)
            => _command.DeleteReply(replyId, userName, cancellationToken);

        public Task<List<CommentReplyDto>> GetRepliesByComment(int commentId, CancellationToken cancellationToken = default)
            => _query.GetRepliesByComment(commentId, cancellationToken);

        public Task<Response> AddReaction(CreateCommentReactionDto dto, CancellationToken cancellationToken = default)
            => _reaction.AddReaction(dto, cancellationToken);

        public Task<Response> RemoveReaction(int commentId, CancellationToken cancellationToken = default)
            => _reaction.RemoveReaction(commentId, cancellationToken);

        public Task<CommentReactionDto?> GetUserReactionStatus(int commentId, CancellationToken cancellationToken = default)
            => _reaction.GetUserReactionStatus(commentId, cancellationToken);
    }
}
