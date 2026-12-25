namespace Easy_Learn.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly Easy_LearnDbContext _context;

        public UnitOfWork(Easy_LearnDbContext context, TimeProvider timeProvider)
        {
            _context = context;

            User = new UserRepository(_context);
            Teacher = new TeacherRepository(_context);
            Comment = new CommentRepository(_context);
            Course = new CourseRepository(_context);
            Prerequisite = new PrerequisiteRepository(_context);
            CourseEntityUserEntity = new GenericRepository<CourseEntityUserEntity>(_context);
            Video = new VideoRepository(_context);
            Order = new OrderRepository(_context, timeProvider);
            OrderDetail = new OrderDetailRepository(_context);
            Category = new CategoryRepository(_context);
            QuestionCourse = new QuestionCourseRepository(_context);
            AnswerQuestion = new AnswerQuestionRepository(_context);
            Favorite = new FavoriteRepository(_context);
            Notification = new NotificationRepository(_context);
            CommentReply = new CommentReplyRepository(_context);
            CommentReaction = new CommentReactionRepository(_context);
            AuditLog = new AuditLogRepository(_context);
            RefreshToken = new RefreshTokenRepository(_context);
            ContactMessage = new ContactMessageRepository(_context);
        }

        public IUserRepository User { get; private set; }
        public ITeacherRepository Teacher { get; private set; }
        public ICommentRepository Comment { get; private set; }
        public ICourseRepository Course { get; private set; }
        public IPrerequisiteRepository Prerequisite { get; private set; }
        public IGenericRepository<CourseEntityUserEntity> CourseEntityUserEntity { get; private set; }
        public IVideoRepository Video { get; private set; }
        public IOrderRepository Order { get; private set; }
        public IOrderDetailRepository OrderDetail { get; private set; }
        public ICategoryRepository Category { get; private set; }
        public IQuestionCourseRepository QuestionCourse { get; private set; }
        public IAnswerQuestionRepository AnswerQuestion { get; private set; }
        public IFavoriteRepository Favorite { get; private set; }
        public INotificationRepository Notification { get; private set; }
        public ICommentReplyRepository CommentReply { get; private set; }
        public ICommentReactionRepository CommentReaction { get; private set; }
        public IAuditLogRepository AuditLog { get; private set; }
        public IRefreshTokenRepository RefreshToken { get; private set; }
        public IContactMessageRepository ContactMessage { get; private set; }



        // The DbContext is owned by the DI container (scoped lifetime); disposing it
        // here would tear down a dependency other services in the same request use.
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }
    }
}
