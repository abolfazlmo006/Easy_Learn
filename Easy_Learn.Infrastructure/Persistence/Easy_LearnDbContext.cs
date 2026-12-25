using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Infrastructure.Persistence
{
    public class Easy_LearnDbContext : IdentityDbContext<UserEntity>
    {
        public Easy_LearnDbContext(DbContextOptions<Easy_LearnDbContext> options) : base(options)
        {

        }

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
        public DbSet<RefreshTokenEntity> RefreshTokens { get; set; }
        public DbSet<ContactMessageEntity> ContactMessages { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity builds its own tables first; its relationships keep their cascade
            // behavior (AspNetUserRoles -> AspNetUsers etc.), which the loop below skips.
            base.OnModelCreating(builder);

            // Model-wide default for domain relationships: no foreign key may cascade
            // unless a per-entity configuration explicitly opts in. The default keeps
            // accidental data loss impossible; each aggregate opts in with a documented
            // OnDelete(...) in Easy_Learn.Infrastructure/Persistence/Configurations.
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (entityType.ClrType.Namespace?.StartsWith("Microsoft.AspNetCore.Identity", StringComparison.Ordinal) == true)
                {
                    continue;
                }

                foreach (var relationship in entityType.GetForeignKeys())
                {
                    relationship.DeleteBehavior = DeleteBehavior.NoAction;
                }
            }

            // Applied last so an explicit per-entity choice always wins over the default.
            builder.ApplyConfigurationsFromAssembly(typeof(Easy_LearnDbContext).Assembly);

            // Note: global query filters on User/Course/Comment make EF log
            // PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning for
            // required dependents. That is expected here: dependents are only reachable
            // through their principal, and we never disable the filters globally.

            // Seed data lives in EasyLearnSeeder (Easy_Learn.Infrastructure/Persistence), not in the model.
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplySoftDeletes();
            ApplyConcurrencyTokens();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplySoftDeletes();
            ApplyConcurrencyTokens();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Central soft-delete policy: a tracked delete of an <see cref="ISoftDeletable"/>
        /// aggregate becomes an update that sets IsDeleted/DeletedAt. Nothing in the
        /// services sets these flags, and raw SQL (ExecuteDelete) still bypasses this -
        /// repositories must use Remove for soft-deletable aggregates.
        /// </summary>
        private void ApplySoftDeletes()
        {
            var now = DateTime.UtcNow;
            foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
            {
                if (entry.State != EntityState.Deleted)
                {
                    continue;
                }

                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.DeletedAt = now;
            }
        }

        /// <summary>
        /// Central optimistic-concurrency policy: every modified <see cref="IVersionedEntity"/>
        /// gets its token incremented. EF sends the *original* token in the UPDATE's WHERE
        /// clause, so a row changed by someone else since it was read matches zero rows and
        /// raises <see cref="DbUpdateConcurrencyException"/>. Runs after
        /// <see cref="ApplySoftDeletes"/> so a soft delete also counts as a change.
        /// </summary>
        private void ApplyConcurrencyTokens()
        {
            foreach (var entry in ChangeTracker.Entries<IVersionedEntity>())
            {
                if (entry.State != EntityState.Modified)
                {
                    continue;
                }

                entry.Entity.Version++;
                entry.Property(e => e.Version).IsModified = true;
            }
        }
    }
}
