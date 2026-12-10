using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class CourseEntityConfiguration : IEntityTypeConfiguration<CourseEntity>
    {
        public void Configure(EntityTypeBuilder<CourseEntity> builder)
        {
            builder.Property(c => c.Name).HasMaxLength(200);
            builder.Property(c => c.ShortDescription).HasMaxLength(1000);
            builder.Property(c => c.Description).HasMaxLength(4000);
            builder.Property(c => c.CourseLevel).HasMaxLength(100);
            builder.Property(c => c.RejectReason).HasMaxLength(1000);
            builder.Property(c => c.Image).HasMaxLength(1000);

            builder.Property(c => c.Price).HasPrecision(18, 2);

            // Optimistic concurrency: admins moderate a course while its teacher edits it.
            // An int token (not SQL Server rowversion) keeps the behaviour provable on the
            // SQLite test database; the DbContext increments it on every update.
            builder.Property(c => c.Version).IsConcurrencyToken();

            // Status enums are stored by name in the existing nvarchar columns, so no
            // column type change is needed. The custom converter has the same string
            // provider type as HasConversion<string>(), but parses tolerantly on read so
            // an unexpected stored value can never throw.
            builder.Property(c => c.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => CourseStatusExtensions.FromString(v))
                .HasMaxLength(20);

            // Catalog lists filter by category and status; dashboards by teacher and status.
            builder.HasIndex(c => new { c.CategoryId, c.Status });
            builder.HasIndex(c => new { c.TeacherId, c.Status });

            // Soft delete: a deleted course is hidden from all normal queries.
            // Note: public listings project through Teacher.User, and UserEntity is also
            // filtered, so a course whose teacher user is soft-deleted disappears from
            // those listings on purpose (Task 2.5 review decision, pinned by a test).
            builder.HasQueryFilter(c => !c.IsDeleted);

            // Lookup tables must never take courses with them: deleting a category or a
            // teacher is blocked while courses still reference it.
            builder.HasOne(c => c.Category)
                .WithMany(cat => cat.Courses)
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Teacher)
                .WithMany(t => t.Courses)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            // Owned children of a course: removed with it on a true hard delete.
            builder.HasMany(c => c.Videos)
                .WithOne(v => v.Course)
                .HasForeignKey(v => v.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Prerequisites)
                .WithOne(p => p.Course)
                .HasForeignKey(p => p.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Students)
                .WithOne(s => s.Course)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Favorites)
                .WithOne(f => f.Course)
                .HasForeignKey(f => f.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.QuestionsCourse)
                .WithOne(q => q.Course)
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Comments are content, not an owned child: a hard course delete must not
            // silently erase discussion (and a soft delete keeps them for restore).
            builder.HasMany(c => c.Comments)
                .WithOne(cm => cm.Course)
                .HasForeignKey(cm => cm.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
