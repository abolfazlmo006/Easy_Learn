using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Data
{
    public class Easy_LearnDbContext : IdentityDbContext<UserEntity>
    {
        public Easy_LearnDbContext(DbContextOptions<Easy_LearnDbContext> options) : base(options)
        {

        }

        public DbSet<UserEntity> Users { get; set; }
        public DbSet<TeacherEntity> Teachers { get; set; }
        public DbSet<CourseEntity> Courses { get; set; }
        public DbSet<CommentEntity> Comments { get; set; }
        public DbSet<VideoEntity> Videos { get; set; }
        public DbSet<PrerequisiteEntity> Prerequisites { get; set; }
        public DbSet<RequestForTeacherEntity> RequestForTeachers { get; set; }
        public DbSet<CourseEntityUserEntity> CourseEntityUserEntities { get; set; }
        public DbSet<OrderEntity> Orders { get; set; }
        public DbSet<OrderDetailEntity> OrderDetails { get; set; }
        public DbSet<CategoryEntity> Categories { get; set; }
        public DbSet<QuestionCourseEntity> QuestionsCourse { get; set; }
        public DbSet<AnswerQuestionEntity> AnswerQuestions { get; set; }
        public DbSet<FavoriteEntity> Favorites { get; set; }
        public DbSet<NotificationEntity> Notifications { get; set; }
        public DbSet<CommentReplyEntity> CommentReplies { get; set; }
        public DbSet<CommentReactionEntity> CommentReactions { get; set; }
        public DbSet<AuditLogEntity> AuditLogs { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {

            builder.ApplyConfigurationsFromAssembly(typeof(Easy_LearnDbContext).Assembly);

            // Model-wide: no foreign key may cascade. Kept here (not in a per-entity
            // configuration) because it applies to every relationship; Task 2.5 will
            // revisit this behavior.
            foreach (var relationship in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.NoAction;
            }

            // Seed data lives in EasyLearnSeeder (Easy_Learn.Data/Persistence), not in the model.
            base.OnModelCreating(builder);
        }

    }
}
