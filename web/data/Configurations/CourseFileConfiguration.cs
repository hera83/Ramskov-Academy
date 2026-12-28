using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;
using web.Infrastructure.Slides;

namespace web.Data.Configurations;

public class CourseFileConfiguration : IEntityTypeConfiguration<CourseFile>
{
    public void Configure(EntityTypeBuilder<CourseFile> builder)
    {
        builder.Property(x => x.CoursePath).HasMaxLength(CourseFormat.MaxPathLength);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.OriginalFileName).HasMaxLength(CourseFormat.MaxPathLength);
        builder.Property(x => x.RelativePath).HasMaxLength(300);
        builder.Property(x => x.ContentType).HasMaxLength(200);
        builder.HasIndex(x => new { x.CourseId, x.CoursePath }).IsUnique();
        builder.HasIndex(x => x.RelativePath).IsUnique();
    }
}
