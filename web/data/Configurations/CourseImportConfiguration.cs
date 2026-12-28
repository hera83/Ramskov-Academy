using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class CourseImportConfiguration : IEntityTypeConfiguration<CourseImport>
{
    public void Configure(EntityTypeBuilder<CourseImport> builder)
    {
        builder.Property(x => x.Slug).HasMaxLength(200);
        builder.Property(x => x.Report).HasMaxLength(1_000_000);
        builder.Property(x => x.OriginalFileName).HasMaxLength(260);
        builder.Property(x => x.RelativePath).HasMaxLength(300);
        builder.Property(x => x.ContentType).HasMaxLength(200);
        builder.HasIndex(x => x.Slug).IsUnique();
    }
}
