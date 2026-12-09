using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class CourseEntityConfiguration : IEntityTypeConfiguration<CourseEntity>
    {
        public void Configure(EntityTypeBuilder<CourseEntity> builder)
        {
            builder.Property(c => c.Name).HasMaxLength(200);
            builder.Property(c => c.Short_Description).HasMaxLength(1000);
            builder.Property(c => c.Description).HasMaxLength(4000);
            builder.Property(c => c.Level_Course).HasMaxLength(100);
            builder.Property(c => c.RejectReason).HasMaxLength(1000);
            builder.Property(c => c.Image).HasMaxLength(1000);

            builder.Property(c => c.Price).HasPrecision(18, 2);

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
        }
    }
}
