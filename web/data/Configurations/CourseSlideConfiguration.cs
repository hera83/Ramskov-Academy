using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;
using web.Infrastructure.Slides;

namespace web.Data.Configurations;

public class CourseSlideConfiguration : IEntityTypeConfiguration<CourseSlide>
{
    public void Configure(EntityTypeBuilder<CourseSlide> builder)
    {
        builder.Property(x => x.FilePath).HasMaxLength(CourseFormat.MaxPathLength);
        builder.Property(x => x.Title).HasMaxLength(CourseFormat.MaxTitleLength);
        builder.Property(x => x.Html).HasMaxLength(CourseFormat.MaxHtmlLength);
        builder.Property(x => x.Notes).HasMaxLength(CourseFormat.MaxNotesLength);
        builder.HasIndex(x => new { x.CourseId, x.Number }).IsUnique();
        builder.HasIndex(x => new { x.CourseId, x.FilePath }).IsUnique();
    }
}
