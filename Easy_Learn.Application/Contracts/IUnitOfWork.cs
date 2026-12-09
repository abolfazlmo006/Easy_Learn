using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_Learn.Application.Contracts
{
    public interface IUnitOfWork : IDisposable
    {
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
    }
}