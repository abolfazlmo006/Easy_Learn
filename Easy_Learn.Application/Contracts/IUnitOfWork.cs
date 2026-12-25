using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_Learn.Application.Contracts
{
    public interface IUnitOfWork
    {
        /// <summary>
        /// Commits every pending change tracked by the shared DbContext.
        /// Repositories stage changes; this is the single commit point.
        /// </summary>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        IUserRepository User { get; }
        ITeacherRepository Teacher { get; }
        ICommentRepository Comment { get; }
        ICourseRepository Course { get; }
        IPrerequisiteRepository Prerequisite { get; }
        IGenericRepository<CourseEntityUserEntity> CourseEntityUserEntity { get; }
        IVideoRepository Video { get; }
        IOrderRepository Order { get; }
        IOrderDetailRepository OrderDetail { get; }
        ICategoryRepository Category { get; }
        IQuestionCourseRepository QuestionCourse { get; }
        IAnswerQuestionRepository AnswerQuestion { get; }
        IFavoriteRepository Favorite { get; }
        INotificationRepository Notification { get; }
        ICommentReplyRepository CommentReply { get; }
        ICommentReactionRepository CommentReaction { get; }
        IAuditLogRepository AuditLog { get; }
        IRefreshTokenRepository RefreshToken { get; }
        IContactMessageRepository ContactMessage { get; }
    }
}
