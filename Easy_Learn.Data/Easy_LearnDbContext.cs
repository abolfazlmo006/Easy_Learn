using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.AspNetCore.Identity;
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

            foreach (var relationship in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.NoAction;
            }

            builder.Entity<CourseEntityUserEntity>()
                .HasKey(c => new
                {
                    c.CourseId,
                    c.UserId
                });

            builder.Entity<FavoriteEntity>().HasKey(f => new
            {
                f.UserId,
                f.CourseId
            });

            // Status enums are stored by name in the existing nvarchar columns, so no
            // column type change is needed. The custom converter has the same string
            // provider type as HasConversion<string>(), but parses tolerantly on read so
            // an unexpected stored value can never throw. HasColumnType keeps
            // nvarchar(max) even though the enum has a HasMaxLength hint.
            builder.Entity<CourseEntity>()
                .Property(c => c.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => CourseStatusExtensions.FromString(v))
                .HasMaxLength(20)
                .HasColumnType("nvarchar(max)");

            builder.Entity<RequestForTeacherEntity>()
                .Property(r => r.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => RequestStatusExtensions.FromString(v))
                .HasMaxLength(20)
                .HasColumnType("nvarchar(max)");
            builder.Entity<TeacherEntity>().HasData(new TeacherEntity() { UserId = "18149c73-0fa1-4a70-bafe-cacc563aa858" ,Id = 1
            });
            // Note: hasher = new PasswordHasher<UserEntity>() produces a different hash on each machine
            // (HashPassword uses Environment.MachineName as salt), which makes every new Migration
            // overwrite the admin password!
            // So we use a fixed pre-computed hash instead (password: Abolfazl@123).
            builder.Entity<UserEntity>()
                .HasData(new UserEntity()
                {
                    Id = "18149c73-0fa1-4a70-bafe-cacc563aa858",
                    Age = 18,
                    UserName = "@AbolfazlAdmin",
                    Full_Name = "Abolfazl mohamadi",
                    NormalizedUserName = "@ABOLFAZLADMIN",
                    Email = "abolfazlmohamadi690@gmail.com",
                    NormalizedEmail = "ABOLFAZLMOHAMADI690@GMAIL.COM",
                    EmailConfirmed = true,
                    PasswordHash = "AQAAAAIAAYagAAAAEMBVywOhhNxvCrHcvgXWh/2Hae/0UwxJI9UrL2QbNkTFIzKiybO6aqC/8Fo+hBPhRw==",
                    // Fixed values - exactly the ones in the initial seed and the real database;
                    // if not pinned, Identity generates a random value each time and Migrations
                    // update these columns for no reason.
                    SecurityStamp = "995a8cbe-cf51-4c6d-90ed-a3ba7da54147",
                    ConcurrencyStamp = "89b90e73-ff6b-4918-b687-30b296e0f35e"
                });

            builder.Entity<IdentityRole>().HasData(
                new IdentityRole()
                {
                    Id = "a9bd493c-5cf6-4001-bc7a-26344444ba4d",
                    Name = "User",
                    NormalizedName = "USER",
                    ConcurrencyStamp = "11111111-1111-1111-1111-111111111111"
                }, new IdentityRole()
                {
                    Id = "f9a5f5ac-92a0-41bb-8344-01f12b7f4626",
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = "22222222-2222-2222-2222-222222222222"
                },
                new IdentityRole()
                {
                    Id = "fe85e993-821b-47c7-807f-1ff608fe3c9b",
                    Name = "Teacher",
                    NormalizedName = "TEACHER",
                    ConcurrencyStamp = "33333333-3333-3333-3333-333333333333"
                });

            builder.Entity<IdentityUserRole<string>>().HasData(
                new IdentityUserRole<string>()
                {
                    RoleId = "f9a5f5ac-92a0-41bb-8344-01f12b7f4626",
                    UserId = "18149c73-0fa1-4a70-bafe-cacc563aa858"
                },
                new IdentityUserRole<string>()
                {
                    RoleId = "a9bd493c-5cf6-4001-bc7a-26344444ba4d",
                    UserId = "18149c73-0fa1-4a70-bafe-cacc563aa858"
                },
                new IdentityUserRole<string>()
                {
                    UserId = "18149c73-0fa1-4a70-bafe-cacc563aa858",
                    RoleId = "fe85e993-821b-47c7-807f-1ff608fe3c9b"
                });

            base.OnModelCreating(builder);
        }

    }
}
