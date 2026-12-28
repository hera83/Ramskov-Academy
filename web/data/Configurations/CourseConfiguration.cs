using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;
using web.Infrastructure.Slides;

namespace web.Data.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.Property(x => x.Slug).HasMaxLength(CourseFormat.MaxSlugLength);
        builder.Property(x => x.Title).HasMaxLength(CourseFormat.MaxTitleLength);
        builder.Property(x => x.Description).HasMaxLength(CourseFormat.MaxDescriptionLength);
        builder.Property(x => x.Category).HasMaxLength(CourseFormat.MaxCategoryLength);
        builder.Property(x => x.CoverPath).HasMaxLength(CourseFormat.MaxPathLength);
        builder.Property(x => x.Folders).HasMaxLength(100_000);
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.HasMany(x => x.Slides).WithOne().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Files).WithOne().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
    }
}
